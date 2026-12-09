import asyncio


async def run():
    for mode in ("deadline", "waiter_cancel", "owner_cancel"):
        gate = asyncio.Event()
        entered = asyncio.Event()
        wait_entered = asyncio.Event()
        effects = 0
        ended = False

        async def work():
            nonlocal effects, ended
            try:
                entered.set()
                await gate.wait()
                effects += 1
            finally:
                ended = True

        worker = asyncio.create_task(work())
        await entered.wait()
        if mode == "owner_cancel":
            worker.cancel()
            try:
                await worker
            except asyncio.CancelledError:
                pass
            else:
                raise AssertionError("owner cancellation did not reach worker")
            assert ended and effects == 0
            print("owner_cancel worker_ended=true effects=0")
            continue

        if mode == "deadline":
            try:
                async with asyncio.timeout_at(asyncio.get_running_loop().time() - 1):
                    await asyncio.shield(worker)
            except TimeoutError:
                pass
            else:
                raise AssertionError("deadline did not expire")
        else:
            async def waiting():
                wait_entered.set()
                await asyncio.shield(worker)

            waiter = asyncio.create_task(waiting())
            await wait_entered.wait()
            waiter.cancel()
            try:
                await waiter
            except asyncio.CancelledError:
                pass
            else:
                raise AssertionError("waiter did not cancel")

        assert not worker.done() and effects == 0
        gate.set()
        await worker
        assert ended and effects == 1
        print(f"{mode} worker_pending_at_return=true effects_after_release=1")


asyncio.run(run())
