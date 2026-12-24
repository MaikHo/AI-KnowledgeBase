"""Synthetic completion order; all exceptions/cancellations explicitly observed."""
import asyncio


async def main():
    loop = asyncio.get_running_loop()
    fault, poor, accepted = (loop.create_future() for _ in range(3))
    exit_gate = asyncio.Event()
    started = asyncio.Event()
    late_effects = 0

    async def late_worker():
        nonlocal late_effects
        started.set()
        await exit_gate.wait()
        late_effects += 1
        return 40

    late = asyncio.create_task(late_worker())
    await started.wait()
    fault.set_exception(RuntimeError("synthetic transport failure"))
    done, pending = await asyncio.wait(
        {fault, poor, accepted, late}, return_when=asyncio.FIRST_COMPLETED
    )
    assert done == {fault} and pending == {poor, accepted, late}
    try:
        fault.result()
        raise AssertionError("Expected transport failure")
    except RuntimeError as err:
        assert str(err) == "synthetic transport failure"

    poor.set_result(20)
    done, pending = await asyncio.wait(pending, return_when=asyncio.FIRST_COMPLETED)
    assert done == {poor} and poor.result() < 80 and pending == {accepted, late}
    accepted.set_result(90)
    done, pending = await asyncio.wait(pending, return_when=asyncio.FIRST_COMPLETED)
    assert done == {accepted} and accepted.result() >= 80 and pending == {late}
    assert not late.done() and late_effects == 0
    exit_gate.set()
    await late
    assert late_effects == 1
    print("fault -> low quality -> accepted -> late worker effect: OK")

    canceled, outstanding = loop.create_future(), loop.create_future()
    canceled.cancel()
    done, pending = await asyncio.wait({canceled, outstanding}, return_when=asyncio.FIRST_COMPLETED)
    assert done == {canceled} and pending == {outstanding} and not outstanding.cancelled()
    try:
        canceled.result()
        raise AssertionError("Expected cancellation")
    except asyncio.CancelledError:
        pass
    outstanding.set_result(90)
    assert await outstanding == 90
    print("first child canceled; contender remains available: OK")


if __name__ == "__main__":
    asyncio.run(main())
