using System.Threading.RateLimiting;

using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
await Check(QueueProcessingOrder.OldestFirst);
await Check(QueueProcessingOrder.NewestFirst);
await CheckCancellation();
CheckPartitionedCapacity();
CheckSharedCapacity();
CheckLayeredCapacity();
CheckSeparateInstances();
Console.WriteLine("7/7: OldestFirst, NewestFirst, Warteschlangen-Abbruch, Modellpartitionen, gemeinsames Backend, zwei Budgets, getrennte Instanzen");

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

// Four deterministic admission probes; names are synthetic and map to a single backend.
void CheckPartitionedCapacity()
{
    using var byModel = PartitionedRateLimiter.Create<string, string>(model =>
        RateLimitPartition.GetConcurrencyLimiter(model, _ => Options(1)));
    using var first = byModel.AttemptAcquire("model-a");
    using var second = byModel.AttemptAcquire("model-b");
    using var same = byModel.AttemptAcquire("model-a");
    Require(first.IsAcquired && second.IsAcquired && !same.IsAcquired,
        "distinct model keys permit two concurrent requests even with a limit of one per key");
    Require(byModel.GetStatistics("model-a")!.CurrentAvailablePermits == 0 &&
            byModel.GetStatistics("model-b")!.CurrentAvailablePermits == 0, "each model counts its own lease");
}

void CheckSharedCapacity()
{
    using var byBackend = PartitionedRateLimiter.Create<string, string>(_ =>
        RateLimitPartition.GetConcurrencyLimiter("synthetic-gpu-1", _ => Options(1)));
    using var first = byBackend.AttemptAcquire("model-a");
    using var other = byBackend.AttemptAcquire("model-b");
    Require(first.IsAcquired && !other.IsAcquired, "models share one physical-owner budget");
    first.Dispose();
    using var after = byBackend.AttemptAcquire("model-b");
    Require(after.IsAcquired, "explicit release makes the shared slot available");
}

void CheckLayeredCapacity()
{
    using var backend = PartitionedRateLimiter.Create<string, string>(_ =>
        RateLimitPartition.GetConcurrencyLimiter("synthetic-gpu-1", _ => Options(2)));
    using var perUser = PartitionedRateLimiter.Create<string, string>(user =>
        RateLimitPartition.GetConcurrencyLimiter(user, _ => Options(1)));
    using var both = PartitionedRateLimiter.CreateChained(backend, perUser);
    using var first = both.AttemptAcquire("user-a");
    using var sameUser = both.AttemptAcquire("user-a");
    Require(first.IsAcquired && !sameUser.IsAcquired, "user limit rejects while backend has one permit");
    Require(backend.GetStatistics("user-b")!.CurrentAvailablePermits == 1,
        "failed second concurrency acquisition returns the first lease");
    using var second = both.AttemptAcquire("user-b");
    using var third = both.AttemptAcquire("user-c");
    Require(second.IsAcquired && !third.IsAcquired, "global capacity spans user partitions");
}

void CheckSeparateInstances()
{
    using var hostA = PartitionedRateLimiter.Create<string, string>(_ =>
        RateLimitPartition.GetConcurrencyLimiter("same-backend", _ => Options(1)));
    using var hostB = PartitionedRateLimiter.Create<string, string>(_ =>
        RateLimitPartition.GetConcurrencyLimiter("same-backend", _ => Options(1)));
    using var a = hostA.AttemptAcquire("model-a");
    using var b = hostB.AttemptAcquire("model-a");
    Require(a.IsAcquired && b.IsAcquired, "equal keys in separate limiter instances do not share state");
}

static ConcurrencyLimiterOptions Options(int permits) => new()
{
    PermitLimit = permits, QueueLimit = 0, QueueProcessingOrder = QueueProcessingOrder.OldestFirst
};

static void Require(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}
