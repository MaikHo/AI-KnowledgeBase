var watchdog = TimeSpan.FromSeconds(10);
await RepeatedCancel();
await CallbackFailure();
await NoCallbacks();

async Task RepeatedCancel()
{
    using var source = new CancellationTokenSource();
    using var callbackEntered = new ManualResetEventSlim();
    using var callbackRelease = new ManualResetEventSlim();
    var workerRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var worker = ObserveOnly(source.Token, workerRelease.Task);
    using var registration = source.Token.Register(() =>
    {
        callbackEntered.Set();
        if (!callbackRelease.Wait(watchdog)) throw new TimeoutException("callback gate");
    });

    Task? first = null;
    try
    {
        first = source.CancelAsync();
        Assert(source.IsCancellationRequested, "flag set synchronously");
        Assert(callbackEntered.Wait(watchdog), "callback entered");
        Assert(!first.IsCompleted && !worker.IsCompleted, "callback and worker held");

        var second = source.CancelAsync();
        Assert(second.IsCompletedSuccessfully && !first.IsCompleted && !worker.IsCompleted,
            "second acknowledgement does not join first or worker");
        Console.WriteLine("repeated|flag=true|second=success|first=pending|worker=pending");

        var callerThread = Environment.CurrentManagedThreadId;
        int lateThread = -1;
        using var late = source.Token.Register(() => lateThread = Environment.CurrentManagedThreadId);
        Assert(lateThread == callerThread && !first.IsCompleted, "late Register called synchronously");
        Console.WriteLine("late-register|same-thread=true|first=pending");

        callbackRelease.Set();
        await first.WaitAsync(watchdog);
        Assert(!worker.IsCompleted, "completed callbacks do not join worker");
        Console.WriteLine("callbacks-finished|first=success|worker=pending");

        workerRelease.SetResult();
        Assert(await worker.WaitAsync(watchdog), "worker observed cancellation at its own gate");
        Console.WriteLine("worker-finished|observed-cancel=true|slot=free");
    }
    finally
    {
        callbackRelease.Set();
        workerRelease.TrySetResult();
        if (first is not null)
            await first.WaitAsync(watchdog);
        await worker.WaitAsync(watchdog);
    }
}

async Task CallbackFailure()
{
    using var source = new CancellationTokenSource();
    int other = 0;
    using var success = source.Token.Register(() => Interlocked.Increment(ref other));
    using var failure = source.Token.Register(() => throw new InvalidOperationException("synthetic"));
    var first = source.CancelAsync();
    try
    {
        await first.WaitAsync(watchdog);
        throw new Exception("expected callback failure");
    }
    catch (AggregateException ex)
    {
        Assert(ex.InnerExceptions.Count == 1 && ex.InnerExceptions[0] is InvalidOperationException,
            "aggregated callback error");
    }
    Assert(first.IsFaulted && other == 1 && source.IsCancellationRequested,
        "another callback still ran");
    Assert(source.CancelAsync().IsCompletedSuccessfully, "repeat does not report the prior fault");
    Console.WriteLine("callback-fault|first=faulted|other=1|second=success|flag=true");
}

async Task NoCallbacks()
{
    using var source = new CancellationTokenSource();
    var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var worker = ObserveOnly(source.Token, release.Task);
    try
    {
        var first = source.CancelAsync();
        Assert(first.IsCompletedSuccessfully && source.IsCancellationRequested && !worker.IsCompleted,
            "no callbacks, worker still held");
        Console.WriteLine("no-callbacks|first=success|worker=pending");
    }
    finally
    {
        release.TrySetResult();
        Assert(await worker.WaitAsync(watchdog), "worker observed cancellation");
    }
}

static async Task<bool> ObserveOnly(CancellationToken token, Task release)
{
    await release;
    return token.IsCancellationRequested;
}

static void Assert(bool value, string reason)
{
    if (!value) throw new InvalidOperationException(reason);
}
