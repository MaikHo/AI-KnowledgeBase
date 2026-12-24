using System.Threading.RateLimiting;

using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
await Check(QueueProcessingOrder.OldestFirst);
await Check(QueueProcessingOrder.NewestFirst);
await CheckCancellation();
CheckPartitionedCapacity();
CheckSharedCapacity();
CheckLayeredCapacity();
CheckSeparateInstances();
CheckWholeDocumentLease();
CheckPageLease();
CheckBoundedPriority();
CheckCancellationNotTerminal();
Console.WriteLine("11/11: OldestFirst, NewestFirst, Warteschlangen-Abbruch, Modellpartitionen, gemeinsames Backend, zwei Budgets, getrennte Instanzen, Dokument-/Seiten-Lease, begrenzter Chat-Vorrang, kein Freigeben vor Terminalsignal");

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

// Deterministic fake model calls: the trace numbers are logical events, not timestamps.
void CheckWholeDocumentLease()
{
    using var model = Make(QueueProcessingOrder.OldestFirst, queue: 0);
    using var pdf = model.AttemptAcquire(1);
    Require(pdf.IsAcquired, "PDF page 1 admitted");
    using var chatDuring = model.AttemptAcquire(1);
    Require(!chatDuring.IsAcquired, "chat cannot preempt page 1");
    // Page 1 completes; the wrapper holds the same lease across page 2.
    using var chatAfterPage1 = model.AttemptAcquire(1);
    Require(!chatAfterPage1.IsAcquired, "document lease still blocks chat");
    pdf.Dispose(); // document completion
    using var chat = model.AttemptAcquire(1);
    Require(chat.IsAcquired, "chat admission after document completion");
}

void CheckPageLease()
{
    using var model = Make(QueueProcessingOrder.OldestFirst, queue: 0);
    using var page1 = model.AttemptAcquire(1);
    Require(page1.IsAcquired, "page 1 admitted");
    using var chatDuring = model.AttemptAcquire(1);
    Require(!chatDuring.IsAcquired, "running inference is not interrupted");
    page1.Dispose(); // confirmed page completion
    using var chat = model.AttemptAcquire(1); // host deliberately serves waiting chat next
    Require(chat.IsAcquired, "waiting chat admitted before page 2");
    using var pageWhileChat = model.AttemptAcquire(1);
    Require(!pageWhileChat.IsAcquired, "page 2 cannot overlap chat");
    chat.Dispose();
    using var page2 = model.AttemptAcquire(1);
    Require(page2.IsAcquired, "background PDF resumes");
}

void CheckBoundedPriority()
{
    using var model = Make(QueueProcessingOrder.OldestFirst, queue: 0);
    var trace = new List<string>();
    var chats = new Queue<string>(["chat-a", "chat-b"]);
    var pages = new Queue<string>(["page-2"]);
    const int maximumChatBurst = 1;
    var burst = 0;
    while (chats.Count + pages.Count > 0)
    {
        bool chooseChat = chats.Count > 0 && (pages.Count == 0 || burst < maximumChatBurst);
        var name = chooseChat ? chats.Dequeue() : pages.Dequeue();
        using var lease = model.AttemptAcquire(1);
        Require(lease.IsAcquired, "previous synthetic model call completed");
        trace.Add(name);
        burst = chooseChat ? burst + 1 : 0;
    }
    Require(trace.SequenceEqual(["chat-a", "page-2", "chat-b"]), "example bounded priority avoids starving the PDF");
}

void CheckCancellationNotTerminal()
{
    using var model = Make(QueueProcessingOrder.OldestFirst, queue: 0);
    using var page = model.AttemptAcquire(1);
    using var clientAbort = new CancellationTokenSource();
    clientAbort.Cancel(); // fake adapter has not confirmed that execution stopped
    using var whileUnknown = model.AttemptAcquire(1);
    Require(clientAbort.IsCancellationRequested && !whileUnknown.IsAcquired, "cancel request is not a terminal model event");
    page.Dispose(); // simulated terminal acknowledgement
    using var next = model.AttemptAcquire(1);
    Require(next.IsAcquired, "acknowledged termination returns capacity");
}

static ConcurrencyLimiterOptions Options(int permits) => new()
{
    PermitLimit = permits, QueueLimit = 0, QueueProcessingOrder = QueueProcessingOrder.OldestFirst
};

static void Require(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}
