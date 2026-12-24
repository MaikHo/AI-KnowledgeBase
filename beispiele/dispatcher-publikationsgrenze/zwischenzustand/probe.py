import asyncio

async def check(guard):
    epoch = 0
    state, observed = [], []
    gate = asyncio.Event()
    entered = asyncio.Event()
    def publish(source, value):
        if guard and source != epoch:
            return
        state[:] = [value]
        observed.append(value)
    async def old():
        entered.set()
        try:
            await gate.wait()
        except asyncio.CancelledError:
            await gate.wait()
        publish(0, "old")
    task = asyncio.create_task(old())
    await entered.wait()
    epoch += 1
    task.cancel()
    gate.set()
    await task
    publish(1, "new")
    assert state == ["new"] and ("old" in observed) != guard
    assert task.done() and not task.cancelled()
    print(f"{guard}: final={state} events={observed} old completed")
async def main():
    for guard in (True, False):
        await check(guard)
asyncio.run(main())
