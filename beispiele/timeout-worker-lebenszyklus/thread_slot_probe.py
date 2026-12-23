"""Offline probe: cancelling a waiter does not end a running blocking call."""
import asyncio
import threading
import unittest


class ThreadLifetimeTests(unittest.IsolatedAsyncioTestCase):
    async def test_cancelled_waiter_releases_slot_while_worker_is_running(self):
        loop = asyncio.get_running_loop()
        slot = asyncio.BoundedSemaphore(1)
        entered_a = asyncio.Event()
        entered_b = asyncio.Event()
        exited_a = asyncio.Event()
        release_a = threading.Event()

        def a():
            loop.call_soon_threadsafe(entered_a.set)
            try:
                if not release_a.wait(5):
                    raise TimeoutError("test cleanup deadline")
            finally:
                loop.call_soon_threadsafe(exited_a.set)

        def b():
            loop.call_soon_threadsafe(entered_b.set)

        async def run(fn):
            async with slot:
                await asyncio.to_thread(fn)

        first = asyncio.create_task(run(a))
        second = None
        try:
            await asyncio.wait_for(entered_a.wait(), 2)
            first.cancel()
            with self.assertRaises(asyncio.CancelledError):
                await first
            self.assertFalse(exited_a.is_set())
            second = asyncio.create_task(run(b))
            await asyncio.wait_for(entered_b.wait(), 2)
            self.assertFalse(exited_a.is_set())
            await second
        finally:
            release_a.set()
            await asyncio.wait_for(exited_a.wait(), 2)
            if second:
                await asyncio.gather(second, return_exceptions=True)
            await asyncio.gather(first, return_exceptions=True)

    async def test_separate_completion_keeps_slot_until_worker_exits(self):
        loop = asyncio.get_running_loop()
        slot = asyncio.BoundedSemaphore(1)
        entered = asyncio.Event()
        cancellation_seen = asyncio.Event()
        contender_waiting = asyncio.Event()
        acquired = asyncio.Event()
        release = threading.Event()

        def blocking():
            loop.call_soon_threadsafe(entered.set)
            if not release.wait(5):
                raise TimeoutError("test cleanup deadline")

        async def owner():
            async with slot:
                work = asyncio.create_task(asyncio.to_thread(blocking))
                try:
                    await asyncio.shield(work)
                except asyncio.CancelledError:
                    cancellation_seen.set()
                    await work
                    raise

        async def contender():
            contender_waiting.set()
            async with slot:
                acquired.set()

        first = asyncio.create_task(owner())
        second = None
        try:
            await asyncio.wait_for(entered.wait(), 2)
            first.cancel()
            await asyncio.wait_for(cancellation_seen.wait(), 2)
            second = asyncio.create_task(contender())
            await asyncio.wait_for(contender_waiting.wait(), 2)
            self.assertFalse(acquired.is_set())
            self.assertFalse(first.done())
            release.set()
            with self.assertRaises(asyncio.CancelledError):
                await asyncio.wait_for(first, 2)
            await asyncio.wait_for(second, 2)
            self.assertTrue(acquired.is_set())
        finally:
            release.set()
            await asyncio.gather(first, *([second] if second else []),
                                 return_exceptions=True)


    async def test_second_cancel_interrupts_cleanup_and_releases_slot_early(self):
        loop = asyncio.get_running_loop()
        slot = asyncio.BoundedSemaphore(1)
        entered = asyncio.Event()
        exited = asyncio.Event()
        cleanup_started = asyncio.Event()
        release = threading.Event()

        def blocking():
            loop.call_soon_threadsafe(entered.set)
            try:
                if not release.wait(5):
                    raise TimeoutError("test cleanup deadline")
            finally:
                loop.call_soon_threadsafe(exited.set)

        async def owner():
            async with slot:
                work = asyncio.create_task(asyncio.to_thread(blocking))
                try:
                    await asyncio.shield(work)
                except asyncio.CancelledError:
                    cleanup_started.set()
                    await work
                    raise

        first = asyncio.create_task(owner())
        try:
            await asyncio.wait_for(entered.wait(), 2)
            first.cancel()
            await asyncio.wait_for(cleanup_started.wait(), 2)
            self.assertFalse(first.done())
            first.cancel()
            with self.assertRaises(asyncio.CancelledError):
                await asyncio.wait_for(first, 2)
            self.assertFalse(exited.is_set())
            await asyncio.wait_for(slot.acquire(), 2)
            try:
                self.assertFalse(exited.is_set())
            finally:
                slot.release()
        finally:
            release.set()
            await asyncio.wait_for(exited.wait(), 2)
            await asyncio.gather(first, return_exceptions=True)

    async def test_independent_slot_owner_outlives_two_waiter_cancellations(self):
        loop = asyncio.get_running_loop()
        slot = asyncio.BoundedSemaphore(1)
        entered = asyncio.Event()
        exited = asyncio.Event()
        first_cancel = asyncio.Event()
        contender_waiting = asyncio.Event()
        contender_acquired = asyncio.Event()
        release = threading.Event()

        def blocking():
            loop.call_soon_threadsafe(entered.set)
            try:
                if not release.wait(5):
                    raise TimeoutError("test cleanup deadline")
            finally:
                loop.call_soon_threadsafe(exited.set)

        async def owner():
            async with slot:
                await asyncio.to_thread(blocking)

        # The host, not the response waiter, owns and retains this task.
        running = asyncio.create_task(owner())

        async def waiter():
            try:
                await asyncio.shield(running)
            except asyncio.CancelledError:
                first_cancel.set()
                await asyncio.shield(running)
                raise

        async def contender():
            contender_waiting.set()
            async with slot:
                contender_acquired.set()

        waiting = asyncio.create_task(waiter())
        second = None
        try:
            await asyncio.wait_for(entered.wait(), 2)
            waiting.cancel()
            await asyncio.wait_for(first_cancel.wait(), 2)
            waiting.cancel()
            with self.assertRaises(asyncio.CancelledError):
                await asyncio.wait_for(waiting, 2)
            self.assertFalse(running.done())
            self.assertFalse(exited.is_set())
            second = asyncio.create_task(contender())
            await asyncio.wait_for(contender_waiting.wait(), 2)
            self.assertFalse(contender_acquired.is_set())
            release.set()
            await asyncio.wait_for(asyncio.shield(running), 2)
            await asyncio.wait_for(second, 2)
            self.assertTrue(exited.is_set())
            self.assertTrue(contender_acquired.is_set())
        finally:
            release.set()
            await asyncio.gather(running, waiting, *([second] if second else []),
                                 return_exceptions=True)
            await asyncio.wait_for(exited.wait(), 2)


if __name__ == "__main__":
    unittest.main(verbosity=2)
