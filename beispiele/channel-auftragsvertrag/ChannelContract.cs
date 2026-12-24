using System.Threading.Channels;

foreach (var mode in Enum.GetValues<BoundedChannelFullMode>())
{
    var dropped = new List<string>();
    var q = Channel.CreateBounded<string>(new(2) { FullMode = mode }, dropped.Add);
    Check(q.Writer.TryWrite("A") && q.Writer.TryWrite("B"), "initial capacity");
    var accepted = q.Writer.TryWrite("C");
    q.Writer.Complete();
    var delivered = new List<string>();
    await foreach (var item in q.Reader.ReadAllAsync())
        delivered.Add(item);
    var actual = (accepted, string.Join(",", delivered), string.Join(",", dropped));
    var expected = mode switch
    {
        BoundedChannelFullMode.Wait => (false, "A,B", ""),
        BoundedChannelFullMode.DropWrite => (true, "A,B", "C"),
        BoundedChannelFullMode.DropNewest => (true, "A,C", "B"),
        BoundedChannelFullMode.DropOldest => (true, "B,C", "A"),
        _ => throw new InvalidOperationException()
    };
    Console.WriteLine($"{mode}: TryWrite(C)={actual.Item1}; geliefert={actual.Item2}; verworfen={actual.Item3}");
    Check(actual == expected, $"{mode}: {actual} != {expected}");
}

var wait = Channel.CreateBounded<string>(1);
Check(wait.Writer.TryWrite("A"), "initially writable");
var pending = wait.Writer.WriteAsync("B");
Check(!pending.IsCompleted, "must wait until room is available");
Check(wait.Reader.TryRead(out var a) && a == "A", "A must come first");
await pending.AsTask().WaitAsync(TimeSpan.FromSeconds(5));
Check(wait.Reader.TryRead(out var b) && b == "B", "B follows released room");

var durableFixture = new Dictionary<string, string> { ["K"] = "queued" };
var hint = Channel.CreateBounded<string>(1);
Check(hint.Writer.TryWrite("K"), "wake in old process");
var newHint = Channel.CreateBounded<string>(1); // simulierte leere Wake-Queue nach Neustart
Check(!newHint.Reader.TryRead(out _), "no old signal in new queue");
foreach (var task in durableFixture.Where(x => x.Value == "queued"))
    Check(newHint.Writer.TryWrite(task.Key), "rediscover pending work");
Check(newHint.Reader.TryRead(out var recovered) && recovered == "K", "discover from ledger");
Console.WriteLine("6/6 ursprüngliche Sollfälle");

// Die Drop-Callback-Ausnahme darf nicht als Rückabwicklung gelten.
int callbackCases = 0;
foreach (var (mode, contents, droppedItem) in new[]
{
    (BoundedChannelFullMode.DropWrite, "A,B", "C"),
    (BoundedChannelFullMode.DropOldest, "B,C", "A"),
    (BoundedChannelFullMode.DropNewest, "A,C", "B")
})
{
    foreach (bool useAsync in new[] { false, true })
    {
        var dropped = new List<string>();
        var ch = Channel.CreateBounded<string>(new(2) { FullMode = mode }, item =>
        {
            dropped.Add(item);
            throw new InvalidOperationException("synthetic callback failure");
        });
        Check(ch.Writer.TryWrite("A") && ch.Writer.TryWrite("B"), "initial capacity");
        bool caught = false;
        try
        {
            if (useAsync) await ch.Writer.WriteAsync("C");
            else ch.Writer.TryWrite("C");
        }
        catch (InvalidOperationException ex) when (ex.Message == "synthetic callback failure")
        {
            caught = true;
        }

        Check(caught, mode + ": expected callback exception");
        ch.Writer.Complete();
        var delivered = new List<string>();
        await foreach (var item in ch.Reader.ReadAllAsync())
            delivered.Add(item);
        Check(string.Join(",", delivered) == contents &&
            string.Join(",", dropped) == droppedItem, mode + ": effect after exception");
        Console.WriteLine($"{mode}/{(useAsync ? "WriteAsync" : "TryWrite")}: exception; geliefert={contents}; verworfen={droppedItem}");
        callbackCases++;
    }
}
Check(callbackCases == 6, "six callback cases");

// Zwei wartende Producer, ein freier Platz: Bereitschaft ist keine Reservierung.
var readiness = Channel.CreateBounded<string>(1);
Check(readiness.Writer.TryWrite("A"), "prefill");
var firstReady = readiness.Writer.WaitToWriteAsync().AsTask();
var secondReady = readiness.Writer.WaitToWriteAsync().AsTask();
Check(!firstReady.IsCompleted && !secondReady.IsCompleted, "both waiting");
Check(readiness.Reader.TryRead(out var prefill) && prefill == "A", "free one slot");
var signals = await Task.WhenAll(firstReady, secondReady).WaitAsync(TimeSpan.FromSeconds(5));
Check(signals.All(signal => signal), "both observe readiness");
Check(readiness.Writer.TryWrite("B") && !readiness.Writer.TryWrite("C"),
    "only one write is accepted");
Check(readiness.Reader.TryRead(out var kept) && kept == "B" && !readiness.Reader.TryRead(out _),
    "exact accepted payload");
Console.WriteLine("WaitToWriteAsync: zwei wartende Producer, zwei true, eine Aufnahme");

int fullReadyCases = 0;
foreach (var mode in new[] { BoundedChannelFullMode.DropWrite,
    BoundedChannelFullMode.DropNewest, BoundedChannelFullMode.DropOldest })
{
    var ch = Channel.CreateBounded<string>(new BoundedChannelOptions(1) { FullMode = mode });
    Check(ch.Writer.TryWrite("A"), "prefill");
    Check(await ch.Writer.WaitToWriteAsync(), mode + ": ready even when full");
    Check(ch.Reader.Count == 1, mode + ": no free slot");
    fullReadyCases++;
}
Check(fullReadyCases == 3, "three drop readiness cases");
Console.WriteLine("16/16 Sollfälle");
static void Check(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}
