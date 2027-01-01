using System.Text.Json;
using var cases = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "cases.json")));
var actual = new List<string>();
foreach (var entry in cases.RootElement.EnumerateArray())
{
    var name = entry.GetProperty("name").GetString();
    var wire = entry.GetProperty("wire").GetString()!;
    actual.Add($"{name}: default-dom={Classify(wire, true)}; strict-dom={Classify(wire, false)}");
}

foreach (string line in actual) Console.WriteLine(line);
if (!actual.SequenceEqual(File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "expected-csharp.txt"))))
    throw new InvalidOperationException("Unexpected terminal classification");

static string Classify(string wire, bool allowDuplicates)
{
    // Same terminal subset, not a full native response parser or transport.
    try
    {
        using var doc = JsonDocument.Parse(wire, new JsonDocumentOptions { AllowDuplicateProperties = allowDuplicates });
        var frame = doc.RootElement;
        if (frame.TryGetProperty("error", out _))
            return "ProviderError";
        if (!frame.TryGetProperty("done", out var done) || done.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            return "ProtocolError";
        if (!done.GetBoolean())
            return "Incomplete";
        if (!frame.TryGetProperty("done_reason", out var reason))
            return "UnknownEnd";
        if (reason.ValueKind != JsonValueKind.String)
            return "ProtocolError";
        return reason.GetString() switch { "stop" => "Candidate", "length" => "OutputLimit", _ => "UnknownEnd" };
    }
    catch (JsonException)
    {
        return "ProtocolError";
    }
}
