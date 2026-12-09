using System.Text.Json;

var path = args.Length == 1 ? args[0] : "cases.json";
using var doc = JsonDocument.Parse(File.ReadAllText(path));
foreach (var fixture in doc.RootElement.EnumerateArray())
{
    var expected = fixture.GetProperty("expected").EnumerateArray().ToArray();
    var observed = fixture.GetProperty("observed").EnumerateArray().ToArray();
    var owners = new Dictionary<string, int>(StringComparer.Ordinal);
    bool Match(JsonElement wanted, JsonElement call) =>
        call.GetProperty("status").GetString() == "completed" &&
        call.GetProperty("name").GetString() == wanted.GetProperty("name").GetString() &&
        wanted.GetProperty("args").EnumerateObject().All(p =>
            call.GetProperty("args").TryGetProperty(p.Name, out var value) &&
            p.Value.GetString() == value.GetString());

    bool Assign(int index, HashSet<string> visited)
    {
        foreach (var call in observed)
        {
            var id = call.GetProperty("id").GetString()!;
            if (!Match(expected[index], call) || !visited.Add(id))
                continue;
            if (owners.TryGetValue(id, out var prior) && !Assign(prior, visited))
                continue;
            owners[id] = index;
            return true;
        }
        return false;
    }

    var count = Enumerable.Range(0, expected.Length)
        .Count(i => Assign(i, new HashSet<string>(StringComparer.Ordinal)));
    var total = Math.Max(expected.Length, observed.Length);
    var unique = observed.Select(c => c.GetProperty("id").GetString())
        .Distinct(StringComparer.Ordinal).Count() == observed.Length;
    var allowed = observed.All(c => c.GetProperty("name").GetString() == "lookup_doc");
    bool pass = unique && allowed && count == total;
    var result = fixture.GetProperty("out");
    var name = fixture.GetProperty("id").GetString();
    if (count != result[0].GetInt32() || total != result[1].GetInt32() || pass != result[2].GetBoolean())
        throw new InvalidOperationException(name);
    Console.WriteLine($"{name} {count}/{total} {pass.ToString().ToLowerInvariant()}");
}
