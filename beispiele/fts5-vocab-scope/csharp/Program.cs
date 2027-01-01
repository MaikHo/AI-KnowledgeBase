using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

// The manifest and oracle are shared with the Python probe.
var root = args.Single();
using var spec = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "queries.json")));
var lines = new List<string>();
foreach (var detail in new[] { "full", "column", "none" })
{
    using var db = new SqliteConnection("Data Source=:memory:");
    db.Open();
    foreach (var statement in spec.RootElement.GetProperty("schema").EnumerateArray())
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = statement.GetString()!.Replace("{detail}", detail, StringComparison.Ordinal);
        cmd.ExecuteNonQuery();
    }
    foreach (var entry in spec.RootElement.GetProperty("queries").EnumerateArray())
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = entry[1].GetString()!;
        using var reader = cmd.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read())
        {
            var values = Enumerable.Range(0, reader.FieldCount).Select(i =>
                reader.IsDBNull(i) ? "NULL" : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture));
            rows.Add(string.Join(",", values));
        }
        lines.Add($"{detail}/{entry[0].GetString()}={string.Join(";", rows)}");
    }
}
var actual = string.Join("\n", lines) + "\n";
if (actual != File.ReadAllText(Path.Combine(root, "expected.txt")))
    throw new InvalidOperationException(actual);
Console.Write(actual);
using var versionDb = new SqliteConnection("Data Source=:memory:");
versionDb.Open();
using var version = versionDb.CreateCommand();
version.CommandText = "SELECT sqlite_version()";
Console.Error.WriteLine($"SQLite {version.ExecuteScalar()}");
