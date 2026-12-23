"""Synthetic public Pydantic AI usage-limit probes, no real provider requests."""
import asyncio
import os
import unittest
from importlib.metadata import version

os.environ["PYDANTIC_AI_NO_VERSION_CHECK"] = "1"
os.environ["PYDANTIC_AI_NO_BANNER"] = "1"

from pydantic_ai import Agent, models
from pydantic_ai.exceptions import UsageLimitExceeded
from pydantic_ai.messages import ModelResponse, TextPart
from pydantic_ai.models.function import FunctionModel
from pydantic_ai.usage import RunUsage, UsageLimits

models.ALLOW_MODEL_REQUESTS = False


class ReservationTests(unittest.IsolatedAsyncioTestCase):
    async def concurrent(self, usage_a, usage_b, first_limit, second_limit, rejected):
        entered = asyncio.Queue()
        release = asyncio.Event()
        async def first(messages, info):
            entered.put_nowait("A")
            await release.wait()
            return ModelResponse(parts=[TextPart("A done")])

        async def second(messages, info):
            entered.put_nowait("B")
            await release.wait()
            return ModelResponse(parts=[TextPart("B done")])

        first_task = asyncio.create_task(Agent(FunctionModel(first)).run(
            "A", usage=usage_a, usage_limits=UsageLimits(request_limit=first_limit)))
        second_task = None
        try:
            self.assertEqual(await asyncio.wait_for(entered.get(), 2), "A")
            self.assertEqual(usage_a.requests, 0)
            second_task = asyncio.create_task(Agent(FunctionModel(second)).run(
                "B", usage=usage_b, usage_limits=UsageLimits(request_limit=second_limit)))
            if rejected:
                with self.assertRaises(UsageLimitExceeded):
                    await asyncio.wait_for(second_task, 2)
                self.assertTrue(entered.empty())
            else:
                self.assertEqual(await asyncio.wait_for(entered.get(), 2), "B")
                self.assertFalse(first_task.done())
                self.assertFalse(second_task.done())
            release.set()
            self.assertEqual((await asyncio.wait_for(first_task, 2)).output, "A done")
            if not rejected:
                self.assertEqual((await asyncio.wait_for(second_task, 2)).output, "B done")
        finally:
            release.set()
            tasks = [first_task] + ([second_task] if second_task is not None else [])
            for task in tasks:
                if not task.done():
                    task.cancel()
            await asyncio.gather(*tasks, return_exceptions=True)

    async def test_same_usage_and_limit_refuses_second_before_model(self):
        usage = RunUsage()
        await self.concurrent(usage, usage, 1, 1, True)
        self.assertEqual(usage.requests, 1)

    async def test_distinct_usage_objects_allow_two_active_calls(self):
        a, b = RunUsage(), RunUsage()
        self.assertEqual(a, b)
        self.assertIsNot(a, b)
        await self.concurrent(a, b, 1, 1, False)
        self.assertEqual((a.requests, b.requests), (1, 1))

    async def test_shared_usage_without_one_limit_does_not_reserve(self):
        usage = RunUsage()
        await self.concurrent(usage, usage, None, 1, False)
        self.assertEqual(usage.requests, 2)

    async def test_failed_call_releases_reservation_and_is_not_counted(self):
        usage, calls = RunUsage(), []
        def fail(messages, info):
            calls.append("failed attempt")
            raise RuntimeError("synthetic")
        def succeed(messages, info):
            calls.append("successful attempt")
            return ModelResponse(parts=[TextPart("done")])
        with self.assertRaisesRegex(RuntimeError, "synthetic"):
            await Agent(FunctionModel(fail)).run(
                "A", usage=usage, usage_limits=UsageLimits(request_limit=1))
        self.assertEqual(usage.requests, 0)
        result = await Agent(FunctionModel(succeed)).run(
            "B", usage=usage, usage_limits=UsageLimits(request_limit=1))
        self.assertEqual(result.output, "done")
        self.assertEqual(usage.requests, 1)
        self.assertEqual(calls, ["failed attempt", "successful attempt"])


if __name__ == "__main__":
    print("pydantic-ai-slim", version("pydantic-ai-slim"))
    unittest.main(verbosity=2)
