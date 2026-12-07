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
Console.WriteLine("6/6 Sollfälle");
static void Check(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}
