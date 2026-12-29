using System.Text.Json;

if (args.Length != 1) throw new ArgumentException("Supply cases.json.");
var cases = JsonSerializer.Deserialize<Scenario[]>(File.ReadAllText(args[0]),
    new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
foreach (var scenario in cases)
{
    var effects = scenario.Resources.Select(resource =>
    {
        var baseline = LastMatch(scenario.Agent.Concat(scenario.Session), scenario.Action, resource);
        return baseline == "ask" ? LastMatch(scenario.Saved, scenario.Action, resource) : baseline;
    }).ToArray();
    var actual = effects.Contains("deny") ? "deny" : effects.Contains("ask") ? "ask" : "allow";
    if (actual != scenario.Expected) throw new InvalidOperationException($"{scenario.Id}: {actual}");
    Console.WriteLine($"{scenario.Id}: {actual}");
}

static string LastMatch(IEnumerable<string[]> rules, string action, string resource)
{
    foreach (var rule in rules.Reverse())
    {
        if (action == "artifact_publish" && rule[2] == "allow" && rule[0] != action) continue;
        if ((rule[0] == "*" || rule[0] == action) && (rule[1] == "*" || rule[1] == resource))
            return rule[2];
    }
    return "ask";
}

record Scenario(string Id, string[][] Agent, string[][] Session, string[][] Saved,
    string Action, string[] Resources, string Expected);
