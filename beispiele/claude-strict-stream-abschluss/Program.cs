using System.Text.Json;
using System.Text;

// A deliberately small synthetic event projection. This is not a Claude SDK or SSE parser.
var cases = JsonSerializer.Deserialize<Case[]>(File.ReadAllText("cases.json"),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
foreach (var test in cases)
{
    var (admitted, early) = Evaluate(test.Events);
    if (!admitted.SequenceEqual(test.Expected) || !early.SequenceEqual(test.EarlyExpected))
        throw new InvalidOperationException($"Failed fixture: {test.Name}");
    Console.WriteLine($"{test.Name}: admitted={admitted.Length}; early={early.Length}; observed-server={test.ObservedServerEffects}");
}
Console.WriteLine($"{cases.Length}/{cases.Length} OK (synthetic proposals, no tools executed)");

static (string[] Admitted, string[] Early) Evaluate(Event[] events)
{
    var blocks = new SortedDictionary<int, Block>();
    bool error = false, terminal = false;
    string? reason = null;
    foreach (var e in events)
    {
        if (terminal) { error = true; break; }
        switch (e.Type)
        {
            case "content_block_start":
                if (reason is not null || e.Index is not int start || start < 0 || string.IsNullOrEmpty(e.Id) ||
                    string.IsNullOrEmpty(e.Name) || !blocks.TryAdd(start, new Block(e.Id, e.Name))) error = true;
                break;
            case "content_block_delta":
                if (reason is not null || e.Index is not int delta || !blocks.TryGetValue(delta, out var append) ||
                    append.Closed || e.Text is null || append.Input.Length + e.Text.Length > 1024) error = true;
                else append.Input.Append(e.Text);
                break;
            case "content_block_stop":
                if (reason is not null || e.Index is not int stop || !blocks.TryGetValue(stop, out var close) || close.Closed) error = true;
                else close.Closed = true;
                break;
            case "message_delta":
                if (reason is not null || e.Reason is null) error = true;
                else reason = e.Reason;
                break;
            case "message_stop": terminal = true; break;
            case "error": error = true; break;
            default: error = true; break;
        }
    }
    // Counterexample only: a host that admits as soon as each closed block validates.
    var early = blocks.Values.Where(Valid).Select(b => b.Id).ToArray();
    var accepted = !error && terminal && reason == "tool_use" && blocks.Count > 0 &&
        blocks.Values.All(Valid) && blocks.Values.Select(b => b.Id).Distinct(StringComparer.Ordinal).Count() == blocks.Count
        ? early : [];
    return (accepted, early);
}

static bool Valid(Block block)
{
    if (!block.Closed || block.Name != "read_status") return false;
    try
    {
        using var doc = JsonDocument.Parse(block.Input.ToString());
        var root = doc.RootElement;
        return root.ValueKind == JsonValueKind.Object && root.EnumerateObject().Count() == 1 &&
            root.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() == "T-1";
    }
    catch (JsonException) { return false; }
}

sealed record Case(string Name, Event[] Events, string[] Expected, string[] EarlyExpected, int ObservedServerEffects);
sealed record Event(string Type, int? Index, string? Id, string? Name, string? Text, string? Reason);
sealed class Block(string id, string name)
{
    public string Id { get; } = id;
    public string Name { get; } = name;
    public StringBuilder Input { get; } = new();
    public bool Closed { get; set; }
}
