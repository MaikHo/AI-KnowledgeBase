using System.Threading.Channels;

static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);
static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static async Task ChannelCompletionBeforeEffect()
{
    var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(2)
    {
        FullMode = BoundedChannelFullMode.Wait
    });
    Check(channel.Writer.TryWrite("A") && channel.Writer.TryWrite("B"), "admission");
    channel.Writer.Complete();
    var entered = Gate();
    var release = Gate();
    var published = false;
    async Task Work()
    {
        Check(await channel.Reader.ReadAsync() == "A", "A");
        Check(await channel.Reader.ReadAsync() == "B", "B");
        entered.SetResult();
        await release.Task;
        published = true;
    }
    var worker = Work();
    try
    {
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await channel.Reader.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        Check(!worker.IsCompleted && !published, "queue completion does not attest effect");
        Check(!channel.Writer.TryWrite("C"), "closed writer rejects new tasks");
    }
    finally { release.TrySetResult(); await worker.WaitAsync(TimeSpan.FromSeconds(5)); }
    Check(published, "effect after worker release");
}

static async Task WhenAllWaitsWithoutCancellingSibling()
{
    using var cancellation = new CancellationTokenSource();
    var entered = Gate();
    var release = Gate();
    var published = false;
    async Task Work()
    {
        entered.SetResult();
        await release.Task.WaitAsync(cancellation.Token);
        published = true;
    }
    var sibling = Work();
    await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
    var failure = Task.FromException(new ArgumentException("synthetic"));
    var group = Task.WhenAll(failure, sibling);
    try
    {
        Check(failure.IsFaulted && !group.IsCompleted, "WhenAll still waits for sibling");
        Check(!cancellation.IsCancellationRequested && !sibling.IsCompleted && !published,
            "sibling not cancelled by group failure");
    }
    finally { release.TrySetResult(); }
    try
    {
        await group.WaitAsync(TimeSpan.FromSeconds(5));
        throw new InvalidOperationException("expected group failure");
    }
    catch (ArgumentException error) when (error.Message == "synthetic") { }
    Check(group.IsFaulted && sibling.IsCompletedSuccessfully && published,
        "failure coexists with sibling effect");
}

static async Task SemaphoreDoesNotBoundWaitingTasks()
{
    using var semaphore = new SemaphoreSlim(1, 1);
    using var stop = new CancellationTokenSource();
    await semaphore.WaitAsync();
    var waiting = Enumerable.Range(0, 32).Select(_ => semaphore.WaitAsync(stop.Token)).ToArray();
    try
    {
        Check(waiting.Length == 32 && waiting.All(t => !t.IsCompleted) &&
              semaphore.CurrentCount == 0, "integer semaphore does not reject waiting tasks");
    }
    finally
    {
        stop.Cancel();
        try { await Task.WhenAll(waiting).WaitAsync(TimeSpan.FromSeconds(5)); }
        catch (OperationCanceledException) { }
        semaphore.Release();
    }
    Check(waiting.All(t => t.IsCanceled) && semaphore.CurrentCount == 1, "all waiting tasks cancelled");
}

static async Task SemaphoreCountsButDoesNotVerifyOwner()
{
    using var semaphore = new SemaphoreSlim(1, 1);
    var aEntered = Gate();
    var bEntered = Gate();
    var releaseA = Gate();
    var releaseB = Gate();
    async Task<string> Worker(TaskCompletionSource entered, TaskCompletionSource release)
    {
        await semaphore.WaitAsync();
        entered.SetResult();
        await release.Task;
        try { semaphore.Release(); return "released"; }
        catch (SemaphoreFullException) { return "too many releases"; }
    }
    var a = Worker(aEntered, releaseA);
    await aEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
    semaphore.Release(); // Intentional misuse: this caller never acquired a permit.
    var b = Worker(bEntered, releaseB);
    try
    {
        await bEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Check(!a.IsCompleted && !b.IsCompleted && semaphore.CurrentCount == 0,
            "two logical holders despite capacity one");
        releaseA.SetResult();
        Check(await a.WaitAsync(TimeSpan.FromSeconds(5)) == "released", "A release");
        releaseB.SetResult();
        Check(await b.WaitAsync(TimeSpan.FromSeconds(5)) == "too many releases", "B over-release");
    }
    finally
    {
        releaseA.TrySetResult(); releaseB.TrySetResult();
        await Task.WhenAll(a, b).WaitAsync(TimeSpan.FromSeconds(5));
    }
}

var cases = new (string Name, Func<Task> Run)[]
{
    ("Channel completion before effect", ChannelCompletionBeforeEffect),
    ("WhenAll waits without cancelling sibling", WhenAllWaitsWithoutCancellingSibling),
    ("Semaphore does not bound waiting tasks", SemaphoreDoesNotBoundWaitingTasks),
    ("Semaphore counts, does not verify owner", SemaphoreCountsButDoesNotVerifyOwner)
};
foreach (var (name, run) in cases)
{
    await run().WaitAsync(TimeSpan.FromSeconds(15));
    Console.WriteLine($"PASS {name}");
}
Console.WriteLine($"{cases.Length}/{cases.Length} scenarios passed.");
