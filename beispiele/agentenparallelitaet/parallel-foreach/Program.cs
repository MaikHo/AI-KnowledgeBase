using System.Collections.Concurrent;

static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

// A deliberately generous watchdog detects a broken test without scheduling by delay.
var deadline = TimeSpan.FromSeconds(15);
var entered = Signal();
var cancellationSeen = Signal();
var release = Signal();
var started = new ConcurrentBag<int>();
var completed = new ConcurrentBag<int>();
var options = new ParallelOptions { MaxDegreeOfParallelism = 2 };
var loop = Parallel.ForEachAsync(Enumerable.Range(0, 4), options, async (id, ct) =>
{
    started.Add(id);
    if (id == 0)
    {
        await entered.Task.WaitAsync(deadline);
        throw new FormatException("synthetic failure");
    }
    if (id == 1)
    {
        using var reg = ct.Register(() => cancellationSeen.TrySetResult());
        entered.TrySetResult();
        // Intentionally ignore cancellation until the controlled target finishes.
        await release.Task.WaitAsync(deadline);
        completed.Add(id);
        return;
    }
    throw new InvalidOperationException("unexpected new iteration");
});
try
{
    await cancellationSeen.Task.WaitAsync(deadline);
    Check(!loop.IsCompleted, "loop finished before active body returned");
    Check(started.Order().SequenceEqual(new[] { 0, 1 }), "unexpected start");
    Check(completed.IsEmpty, "effect happened before release");
    release.TrySetResult();
    try { await loop.WaitAsync(deadline); throw new InvalidOperationException("expected failure"); }
    catch (FormatException) { }
    Check(completed.ToArray().SequenceEqual(new[] { 1 }), "late effect missing");
    Check(started.Order().SequenceEqual(new[] { 0, 1 }), "new iteration after fault");
    Console.WriteLine("PASS: sibling cancellation requested; loop waits for actual body return; late effect observed");
}
finally { release.TrySetResult(); }

// Deliberate misuse: returning before work finishes escapes the iteration bound.
var childRelease = Signal();
var children = new ConcurrentBag<Task>();
var childStarted = 0;
try
{
    await Parallel.ForEachAsync(Enumerable.Range(0, 4), options, (_, _) =>
    {
        children.Add(Child());
        return ValueTask.CompletedTask;
    }).WaitAsync(deadline);
    Check(childStarted == 4 && children.Count == 4 && children.All(t => !t.IsCompleted),
        "detached-work control did not exceed DOP or already completed");
    childRelease.TrySetResult();
    await Task.WhenAll(children).WaitAsync(deadline);
    Console.WriteLine("PASS: DOP 2 covers bodies, not four intentionally detached children");
}
finally { childRelease.TrySetResult(); }

async Task Child()
{
    Interlocked.Increment(ref childStarted);
    await childRelease.Task.WaitAsync(deadline);
}
