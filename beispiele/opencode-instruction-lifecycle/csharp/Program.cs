using System.Text;
using System.Text.Json;

const int Limit = 512 * 1024;
string[] names = ["AGENTS.md", "CLAUDE.md"];
if (args.Length != 1) throw new ArgumentException("Supply the fixture directory.");
var root = Path.GetFullPath(args[0]);
var cases = JsonSerializer.Deserialize<Case[]>(File.ReadAllText(Path.Combine(root, "cases.json")),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
var actual = string.Join("\n", cases.Select(Run)) + "\n";
if (actual != File.ReadAllText(Path.Combine(root, "expected.txt")))
    throw new InvalidOperationException(actual);
Console.Write(actual);

string Run(Case c)
{
    var history = c.History.ToList();
    var seen = history.Select(x => x.Split(':', 2)[0]).ToHashSet(StringComparer.Ordinal);
    string[] values = [c.Agents, c.Claude];
    var folder = Directory.CreateTempSubdirectory("instruction-probe-");
    try
    {
        for (var i = 0; i < names.Length; i++)
        {
            var value = values[i];
            if (value is "absent" or "denied" or "unavailable") continue;
            var bytes = value.StartsWith("bytes:", StringComparison.Ordinal)
                ? Enumerable.Repeat((byte)'x', int.Parse(value[6..])).ToArray()
                : Encoding.UTF8.GetBytes(value);
            File.WriteAllBytes(Path.Combine(folder.FullName, names[i]), bytes);
        }
        var stop = Array.FindIndex(names, seen.Contains);
        if (stop < 0) stop = names.Length;
        string? selected = null;
        if (!c.Direct)
            for (var i = 0; i < stop; i++)
            {
                selected = Read(Path.Combine(folder.FullName, names[i]), values[i]);
                if (selected is not null) break;
            }
        if (selected is not null && selected != "unavailable") history.Add(selected);
        return $"{c.Id}|{selected ?? "none"}|{(history.Count == 0 ? "-" : string.Join(',', history))}";
    }
    finally { folder.Delete(recursive: true); }
}

string? Read(string path, string value)
{
    // Explicit simulated outcomes, not real provider or filesystem error injection.
    if (value == "unavailable") return "unavailable";
    if (value is "denied" or "absent" || !File.Exists(path)) return null;
    using var stream = File.OpenRead(path);
    var buffer = new byte[Limit + 1];
    var count = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
    if (stream.Length > Limit || count > Limit) return null;
    return Path.GetFileName(path) + ":" +
        (count == 0 || count > 100 ? $"{count}bytes" : Encoding.UTF8.GetString(buffer, 0, count));
}

sealed record Case(string Id, string[] History, string Agents, string Claude, bool Direct);
