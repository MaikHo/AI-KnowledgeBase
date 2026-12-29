using System.Text.Json;

// Synthetic client policy, not Basalt's runtime or an admission/authorization check.
if (args.Length != 1)
    throw new ArgumentException("Pass the shared cases.json path.");
using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
foreach (var fixture in doc.RootElement.EnumerateArray())
{
    var result = Classify(fixture);
    var name = fixture.GetProperty("name").GetString();
    if (result != fixture.GetProperty("expected").GetString())
        throw new InvalidOperationException($"{name}: {result}");
    Console.WriteLine($"{name}: {result}");
}

static string Classify(JsonElement fixture)
{
    if (fixture.GetProperty("response_status").GetInt32() != 200)
        return "catalog_unavailable";
    var target = fixture.GetProperty("target").GetString();
    var matches = fixture.GetProperty("models").EnumerateArray()
        .Where(row => row.GetProperty("id").GetString() == target).ToArray();
    if (matches.Length > 1) return "invalid_catalog";
    if (matches.Length == 0) return "unknown_target";
    var row = matches[0];
    var state = row.TryGetProperty("status", out var status) && status.TryGetProperty("value", out var value)
        ? value.GetString() : null;
    return state switch
    {
        "starting" => "registration_pending",
        "failed" => "failed",
        "loading" => "weight_loading",
        "unloaded" => "cold_candidate",
        "loaded" when row.TryGetProperty("asleep", out var asleep) && asleep.ValueKind == JsonValueKind.True => "asleep_candidate",
        "loaded" when row.TryGetProperty("asleep", out var awake) && awake.ValueKind == JsonValueKind.False => "warm_candidate",
        _ => "unknown_state"
    };
}
