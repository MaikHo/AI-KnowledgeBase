"""Synthetic in-process host oracle, not the OpenCode implementation."""
import asyncio


async def probe(mode):
    stop, cleanup, release, successor, finish = (asyncio.Event() for _ in range(5))
    terminal = asyncio.get_running_loop().create_future()
    pending = mode == 'before-stop'
    draining = 1
    ack_count = 0

    def interrupt():
        nonlocal pending, ack_count
        pending = False  # local intent: clear wakes recorded so far
        if stop.is_set():
            return False
        ack_count += 1
        stop.set()
        return True

    async def worker():
        nonlocal draining, pending
        await stop.wait()
        cleanup.set()
        await release.wait()
        terminal.cancel()  # independent outcome of the first run
        if pending:
            pending = False
            draining += 1
            successor.set()
            await finish.wait()

    idle = asyncio.create_task(worker())
    assert interrupt()
    await cleanup.wait()
    assert not idle.done() and not terminal.done() and not pending
    if mode in ('during-cleanup', 'repeated-stop'):
        pending = True
    if mode == 'repeated-stop':
        assert not interrupt() and not pending  # silence, not a second cancellation
    release.set()
    if mode == 'during-cleanup':
        await successor.wait()
        assert terminal.cancelled() and not idle.done() and draining == 2
        finish.set()
    await idle  # successful wait does not mean first run succeeded
    assert terminal.cancelled() and idle.done() and not pending and ack_count == 1
    assert draining == (2 if mode == 'during-cleanup' else 1)
    print(f'{mode}: ack=1; cleanup-blocks-idle=true; first=cancelled; drains={draining}; idle=success')


async def main():
    for mode in ('none', 'before-stop', 'during-cleanup', 'repeated-stop'):
        await asyncio.wait_for(probe(mode), timeout=5)


if __name__ == '__main__':
    asyncio.run(main())
