using System.Threading.RateLimiting;

using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
await Check(QueueProcessingOrder.OldestFirst);
await Check(QueueProcessingOrder.NewestFirst);
await CheckCancellation();
Console.WriteLine("3/3: OldestFirst, NewestFirst, Warteschlangen-Abbruch");

ConcurrencyLimiter Make(QueueProcessingOrder order, int permits = 1, int queue = 1) =>
    new(new ConcurrencyLimiterOptions { PermitLimit = permits, QueueLimit = queue, QueueProcessingOrder = order });

async Task Check(QueueProcessingOrder order)
{
    using var limiter = Make(order);
    using var active = limiter.AttemptAcquire(1);
    Require(active.IsAcquired, "initial lease");
    var first = limiter.AcquireAsync(1, stop.Token).AsTask();
    Require(!first.IsCompleted, "first waits");
    var second = limiter.AcquireAsync(1, stop.Token).AsTask();
    var newestWins = order == QueueProcessingOrder.NewestFirst;
    var rejected = newestWins ? first : second;
    var waiting = newestWins ? second : first;
    Require(!waiting.IsCompleted, "survivor waits");
    using var rejectedLease = await rejected.WaitAsync(stop.Token);
    Require(!rejectedLease.IsAcquired, "excess request must be denied");
    active.Dispose();
    using var next = await waiting.WaitAsync(stop.Token);
    Require(next.IsAcquired, "expected waiter got lease");
}

async Task CheckCancellation()
{
    using var limiter = Make(QueueProcessingOrder.OldestFirst, permits: 2, queue: 2);
    using var active = limiter.AttemptAcquire(2);
    Require(active.IsAcquired, "both permits leased");
    using var abort = new CancellationTokenSource();
    var pending = limiter.AcquireAsync(2, abort.Token).AsTask();
    Require(!pending.IsCompleted && limiter.GetStatistics()!.CurrentQueuedCount == 2, "one request consumes two queue permits");
    using var beforeCancel = await limiter.AcquireAsync(1, stop.Token);
    Require(!beforeCancel.IsAcquired, "queue full although only one request waits");
    abort.Cancel();
    try { using var unexpected = await pending.WaitAsync(stop.Token); throw new Exception("cancel was ignored"); }
    catch (OperationCanceledException ex) when (ex.CancellationToken == abort.Token) { }
    var replacement = limiter.AcquireAsync(1, stop.Token).AsTask();
    Require(!replacement.IsCompleted && limiter.GetStatistics()!.CurrentQueuedCount == 1, "queue capacity recovered");
    active.Dispose();
    using var acquired = await replacement.WaitAsync(stop.Token);
    Require(acquired.IsAcquired, "replacement got lease");
}

static void Require(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}
