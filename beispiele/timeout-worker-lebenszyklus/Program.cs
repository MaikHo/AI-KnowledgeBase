using System.Threading;
using System.Threading.Tasks;

static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);
static void Check(bool ok)
{
    if (!ok) throw new InvalidOperationException("contract violated");
}

foreach (var mode in new[] { "deadline", "waiter_cancel", "owner_cancel" })
{
    var gate = Gate();
    var entered = Gate();
    using var owner = new CancellationTokenSource();
    using var waiter = new CancellationTokenSource();
    var effects = 0;
    var ended = false;
    async Task Work()
    {
        try
        {
            entered.SetResult();
            await gate.Task.WaitAsync(owner.Token);
            Interlocked.Increment(ref effects);
        }
        finally { ended = true; }
    }

    var work = Work();
    await entered.Task;
    if (mode == "owner_cancel")
    {
        owner.Cancel();
        try { await work; throw new InvalidOperationException(); }
        catch (OperationCanceledException) { }
        Check(ended && effects == 0);
        Console.WriteLine("owner_cancel worker_ended=true effects=0");
        continue;
    }

    if (mode == "deadline")
    {
        try { await work.WaitAsync(TimeSpan.Zero); throw new InvalidOperationException(); }
        catch (TimeoutException) { }
    }
    else
    {
        var waiting = work.WaitAsync(waiter.Token);
        waiter.Cancel();
        try { await waiting; throw new InvalidOperationException(); }
        catch (OperationCanceledException) { }
    }

    Check(!work.IsCompleted && effects == 0);
    gate.SetResult();
    await work;
    Check(ended && effects == 1);
    Console.WriteLine($"{mode} worker_pending_at_return=true effects_after_release=1");
}
