import asyncio


async def main():
    loop = asyncio.get_running_loop()
    seen = []
    queued = loop.call_soon(seen.append, "queued")
    queued.cancel()

    def started():
        running.cancel()
        seen.append("still-ran")

    running = loop.call_soon(started)
    epoch = 0

    def publish(source_epoch, value):
        if source_epoch == epoch:
            seen.append(value)

    loop.call_soon(publish, epoch, "stale")
    epoch += 1
    loop.call_soon(publish, epoch, "fresh")
    drained = asyncio.Event()
    loop.call_soon(drained.set)
    await drained.wait()
    checks = [
        ("queued-cancel", "queued" not in seen),
        ("started-not-preempted", "still-ran" in seen),
        ("publish-generation-gate", seen == ["still-ran", "fresh"]),
    ]
    failed = [name for name, ok in checks if not ok]
    if failed:
        raise SystemExit(failed)
    for name, _ in checks:
        print(name)


if __name__ == "__main__":
    asyncio.run(main())
