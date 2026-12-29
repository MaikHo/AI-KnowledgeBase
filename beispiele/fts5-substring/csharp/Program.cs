using Microsoft.Data.Sqlite;

using var db = new SqliteConnection("Data Source=:memory:");
db.Open();
using (var command = db.CreateCommand())
{
    command.CommandText = "SELECT sqlite_version()";
    Console.WriteLine($"SQLite {command.ExecuteScalar()}");
    command.CommandText = "CREATE VIRTUAL TABLE t USING fts5(body, tokenize='trigram')";
    command.ExecuteNonQuery();
}
foreach (string text in new[] {"code AB_12", "code ABX12", "x😀y", "xy", "Äpfel", "äpfel", "a100%", "a100X"})
{
    using var command = db.CreateCommand();
    command.CommandText = "INSERT INTO t VALUES ($text)";
    command.Parameters.AddWithValue("$text", text);
    command.ExecuteNonQuery();
}
(string Name, string Predicate, string Pattern, long[] Expected, string Plan)[] cases =
[
    ("short-match", "body MATCH $p", "\"AB\"", [], "M0"),
    ("three-match", "body MATCH $p", "\"AB_\"", [1], "M0"),
    ("wildcard-like", "body LIKE $p", "%AB_12%", [1,2], "L0"),
    ("literal-like", "body LIKE $p ESCAPE '!'", "%AB!_12%", [1], ""),
    ("short-like", "body LIKE $p", "%AB%", [1,2], "L0"),
    ("two-scalars-match", "body MATCH $p", "\"😀y\"", [], "M0"),
    ("three-scalars-match", "body MATCH $p", "\"x😀y\"", [3], "M0"),
    ("trigram-case", "body MATCH $p", "\"äpf\"", [5,6], "M0"),
    ("like-case", "body LIKE $p", "%äpf%", [6], "L0"),
    ("wildcard-percent", "body LIKE $p", "%100%%", [7,8], "L0"),
    ("literal-percent", "body LIKE $p ESCAPE '!'", "%100!%%", [7], "")
];
foreach (var test in cases)
{
    using var command = db.CreateCommand();
    string query = "SELECT rowid FROM t WHERE " + test.Predicate;
    command.CommandText = query + " ORDER BY rowid";
    command.Parameters.AddWithValue("$p", test.Pattern);
    var result = new List<long>();
    using (var rows = command.ExecuteReader())
        while (rows.Read()) result.Add(rows.GetInt64(0));
    if (!result.SequenceEqual(test.Expected))
        throw new InvalidOperationException(test.Name + ": unexpected IDs");
    command.CommandText = "EXPLAIN QUERY PLAN " + query;
    using var plan = command.ExecuteReader();
    if (!plan.Read() || !plan.GetString(3).EndsWith("INDEX 0:" + test.Plan, StringComparison.Ordinal))
        throw new InvalidOperationException(test.Name + ": unexpected plan");
    Console.WriteLine($"{test.Name}: {(result.Count == 0 ? "-" : string.Join(",", result))} | {(test.Plan.Length == 0 ? "none" : test.Plan)}");
}
