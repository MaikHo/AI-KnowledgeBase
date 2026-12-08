using System.Net;
using System.Text;
using System.Text.Json;

const string Call = """{"done":false,"message":{"tool_calls":[{"function":{"name":"preview","arguments":{"topic":"Größe"}}}]}}""";
const string Done = """{"done":true,"done_reason":"stop"}""";
const string Error = """{"error":"synthetic"}""";
var cases = new (string Name, int Code, string Body, bool Cancel, StreamEnd End, int Calls)[]
{
    ("complete", 200, Join(Call, Done), false, StreamEnd.Completed, 1),
    ("midstream-error", 200, Join(Call, Error), false, StreamEnd.ProviderError, 0),
    ("error-before-done", 200, Join(Call, """{"error":"synthetic","done":true}"""), false, StreamEnd.ProviderError, 0),
    ("clean-eof-is-not-done", 200, Join(Call), false, StreamEnd.Incomplete, 0),
    ("partial-line", 200, Join(Call) + """{"done":tr""", false, StreamEnd.Incomplete, 0),
    ("non-success-http", 503, Join(Call, Done), false, StreamEnd.HttpFailure, 0),
    ("invalid-json", 200, Join(Call, "{}{", Done), false, StreamEnd.ProtocolError, 0),
    ("line-budget", 200, Join(Call, new string('x', 257), Done), false, StreamEnd.Limit, 0),
    ("length-is-not-stop", 200, Join(Call, """{"done":true,"done_reason":"length"}"""), false, StreamEnd.UnacceptedCompletion, 0),
    ("cancel-before-read", 200, Join(Call, Done), true, StreamEnd.Canceled, 0),
};
int failed = 0;
foreach (var c in cases)
{
    using var body = new MemoryStream(Encoding.UTF8.GetBytes(c.Body));
    using var token = new CancellationTokenSource();
    if (c.Cancel) token.Cancel();
    var turn = await ReadTurnAsync((HttpStatusCode)c.Code, body, token.Token);
    // Repräsentiert ausschließlich Übergabe als Kandidat, nicht Ausführung oder Freigabe.
    int accepted = turn.End == StreamEnd.Completed ? turn.Proposals.Count : 0;
    bool correctPayload = accepted == 0 || turn.Proposals[0].GetProperty("function")
        .GetProperty("arguments").GetProperty("topic").GetString() == "Größe";
    bool pass = turn.End == c.End && accepted == c.Calls && correctPayload;
    Console.WriteLine($"{(pass ? "PASS" : "FAIL")} {c.Name}: {turn.End}, proposals={accepted}");
    if (!pass) failed++;
}
failed += await LoopbackProbe.RunAsync(Call, Done, (code, body, ct) => ReadTurnAsync(code, body, ct));
failed += await Measure("thinking-then-text", Join(
    """{"done":false,"message":{"thinking":"Zwischenstand"}}""",
    """{"done":false,"message":{"content":""}}""",
    """{"done":false,"message":{"content":"Grün"}}""",
    """{"done":true,"done_reason":"stop","eval_count":9}"""), new(1, null, 3, 9), StreamEnd.Completed);
failed += await Measure("tool-only-no-text", Join(Call, Done), new(null, 1, null, null), StreamEnd.Completed);
failed += await Measure("partial-text-then-error",
    Join("""{"done":false,"message":{"content":"Grün"}}""", Error),
    new(null, null, 1, null), StreamEnd.ProviderError);
failed += await Measure("unaccepted-usage",
    Join("""{"done":true,"done_reason":"length","eval_count":9}"""),
    new(null, null, null, null), StreamEnd.UnacceptedCompletion);
return failed == 0 ? 0 : 1;

static async Task<int> Measure(string name, string wire, Sample expected, StreamEnd status)
{
    using var body = new MemoryStream(Encoding.UTF8.GetBytes(wire));
    long ticks = 0;
    var meter = new FrameMeter(() => ++ticks);
    var turn = await ReadTurnAsync(HttpStatusCode.OK, body, CancellationToken.None, meter);
    bool pass = turn.End == status && meter.Value == expected;
    Console.WriteLine($"{(pass ? "PASS" : "FAIL")} {name}: {turn.End}, {meter.Value}");
    return pass ? 0 : 1;
}

static string Join(params string[] lines) => string.Join("\n", lines) + "\n";

// Begrenzte NDJSON-Testimplementierung für vollständige Tool-Call-Objekte,
// ohne Anbieter-SDK, Netzbetrieb oder eigentliche Tool-Ausführung.
static async Task<Turn> ReadTurnAsync(HttpStatusCode code, Stream body, CancellationToken ct, FrameMeter? meter = null)
{
    if ((int)code is < 200 or >= 300) return Reject(StreamEnd.HttpFailure);
    var chunk = new byte[7]; // Bewusst klein: Zeilen und UTF-8 können fragmentiert sein.
    var line = new byte[256];
    var proposals = new List<JsonElement>();
    int end = 0;
    int total = 0;
    try
    {
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            int read = await body.ReadAsync(chunk.AsMemory(), ct);
            if (read == 0) return Reject(StreamEnd.Incomplete);
            for (int i = 0; i < read; i++)
            {
                ct.ThrowIfCancellationRequested();
                if (++total > 4096) return Reject(StreamEnd.Limit);
                if (chunk[i] != (byte)'\n')
                {
                    if (end == line.Length) return Reject(StreamEnd.Limit);
                    line[end++] = chunk[i];
                    continue;
                }

                using var doc = JsonDocument.Parse(line.AsMemory(0, end),
                    new JsonDocumentOptions { MaxDepth = 16 });
                end = 0;
                var frame = doc.RootElement;
                if (frame.ValueKind != JsonValueKind.Object) return Reject(StreamEnd.ProtocolError);
                if (frame.TryGetProperty("error", out _)) return Reject(StreamEnd.ProviderError);
                if (!frame.TryGetProperty("done", out var done) ||
                    done.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                    return Reject(StreamEnd.ProtocolError);
                var observedAt = meter?.Timestamp();
                if (frame.TryGetProperty("message", out var message))
                {
                    if (message.ValueKind != JsonValueKind.Object) return Reject(StreamEnd.ProtocolError);
                    if (message.TryGetProperty("tool_calls", out var tools))
                    {
                        if (tools.ValueKind != JsonValueKind.Array) return Reject(StreamEnd.ProtocolError);
                        foreach (var tool in tools.EnumerateArray())
                        {
                            if (proposals.Count == 8) return Reject(StreamEnd.Limit);
                            if (tool.ValueKind != JsonValueKind.Object) return Reject(StreamEnd.ProtocolError);
                            proposals.Add(tool.Clone());
                        }
                    }
                }
                if (observedAt is long stamp) meter!.Observe(frame, stamp);
                if (done.GetBoolean())
                {
                    if (!frame.TryGetProperty("done_reason", out var reason) ||
                        reason.ValueKind != JsonValueKind.String || reason.GetString() != "stop")
                        return Reject(StreamEnd.UnacceptedCompletion);
                    meter?.Complete(frame);
                    return new Turn(StreamEnd.Completed, proposals);
                }
            }
        }
    }
    catch (JsonException) { return Reject(StreamEnd.ProtocolError); }
    catch (IOException) { return Reject(StreamEnd.Incomplete); }
    catch (OperationCanceledException) when (ct.IsCancellationRequested)
    {
        return Reject(StreamEnd.Canceled);
    }

    static Turn Reject(StreamEnd end) => new(end, []);
}

enum StreamEnd { Completed, ProviderError, Incomplete, HttpFailure, ProtocolError, Limit, Canceled, UnacceptedCompletion }
sealed record Turn(StreamEnd End, IReadOnlyList<JsonElement> Proposals);
