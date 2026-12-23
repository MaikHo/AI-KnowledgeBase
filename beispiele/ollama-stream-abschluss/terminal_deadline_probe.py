"""Controlled terminal-frame/deadline cases. No HTTP, SDK or model."""
import asyncio
import unittest


async def frames(reason="length"):
    yield ("Text", "synthetic partial")
    yield ("Terminal", reason)


def terminal_status(reason):
    if reason == "length":
        return "OutputLimit"
    if reason == "stop":
        return "CandidateForValidation"
    return "UnknownEnd"


def decide(reason, cancellation_requested, deadline, now):
    # Example host policy: cancellation already requested at this boundary
    # takes precedence over elapsed deadline, then the provider reason.
    if cancellation_requested:
        return "Cancelled"
    if now >= deadline:
        return "Deadline"
    return terminal_status(reason)


async def probe(mode, reason="length"):
    loop = asyncio.get_running_loop()
    deadline = loop.time() + 60
    cancelled = asyncio.Event()
    async with asyncio.timeout_at(deadline) as timeout:
        async for kind, value in frames(reason):
            if kind == "Text":
                if mode != "on_time":
                    # Simulate the deadline moving into the past while the
                    # consumer holds a previously delivered text delta.
                    deadline = loop.time() - 1
                    timeout.reschedule(deadline)
                if mode == "checkpoint":
                    # A zero-duration yield lets the scheduled cancellation run.
                    await asyncio.sleep(0)
                if mode == "cancel":
                    cancelled.set()
                continue
            if mode == "unguarded":
                return terminal_status(value), timeout.expired()
            return decide(value, cancelled.is_set(), deadline, loop.time()), timeout.expired()
    raise AssertionError("synthetic terminal frame missing")


class TerminalDeadlineTests(unittest.IsolatedAsyncioTestCase):
    async def test_past_deadline_can_be_missed_without_suspension(self):
        self.assertEqual(await probe("unguarded"), ("OutputLimit", False))

    async def test_explicit_clock_guard(self):
        self.assertEqual(await probe("guarded"), ("Deadline", False))

    async def test_cooperative_checkpoint(self):
        with self.assertRaises(TimeoutError):
            await probe("checkpoint")

    async def test_user_flag_precedes_deadline_by_example_policy(self):
        self.assertEqual(await probe("cancel"), ("Cancelled", False))

    async def test_on_time_provider_reason_distinct(self):
        for reason, expected in (("length", "OutputLimit"),
                                 ("stop", "CandidateForValidation"),
                                 ("unknown", "UnknownEnd")):
            with self.subTest(reason=reason):
                self.assertEqual(await probe("on_time", reason), (expected, False))


if __name__ == "__main__":
    unittest.main(verbosity=2)
