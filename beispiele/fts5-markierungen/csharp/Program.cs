using Microsoft.Data.Sqlite;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = new UTF8Encoding(false);
if (args.Length != 1) throw new ArgumentException("Pass the shared cases.json path.");
using var cases = JsonDocument.Parse(File.ReadAllText(args[0]));
using var db = new SqliteConnection("Data Source=:memory:");
db.Open();
using (var create = db.CreateCommand())
{
    create.CommandText = "SELECT sqlite_version()";
    Console.Error.WriteLine($".NET {Environment.Version}, SQLite {create.ExecuteScalar()}");
    create.CommandText = "CREATE VIRTUAL TABLE docs USING fts5(body, tokenize='unicode61')";
    create.ExecuteNonQuery();
}

var results = new Dictionary<string, (string Body, string Highlight, string Snippet)>();
int id = 0;
foreach (var entry in cases.RootElement.EnumerateArray())
{
    string Value(string key) => entry.GetProperty(key).GetString()!;
    id++;
    using var insert = db.CreateCommand();
    insert.CommandText = "INSERT INTO docs(rowid,body) VALUES ($row,$body)";
    insert.Parameters.AddWithValue("$row", id);
    insert.Parameters.AddWithValue("$body", Value("body"));
    insert.ExecuteNonQuery();
    using var query = db.CreateCommand();
    query.CommandText = """
        SELECT rowid, body, highlight(docs,0,$start,$end),
               snippet(docs,0,$start,$end,$ellipsis,$tokens)
        FROM docs WHERE rowid=$row AND docs MATCH $query
        """;
    query.Parameters.AddWithValue("$row", id);
    foreach (string key in new[] { "start", "end", "ellipsis", "query" })
        query.Parameters.AddWithValue("$" + key, Value(key));
    query.Parameters.AddWithValue("$tokens", entry.GetProperty("tokens").GetInt32());
    using var reader = query.ExecuteReader();
    Check(reader.Read(), "missing result");
    var observed = (Body: reader.GetString(1), Highlight: reader.GetString(2), Snippet: reader.GetString(3));
    Check(reader.GetInt64(0) == id && observed == (Value("body"), Value("highlight"), Value("snippet")),
        Value("id"));
    Check(!reader.Read(), "duplicate result");
    results.Add(Value("id"), observed);
    Console.WriteLine($"{Value("id")}: {observed.Highlight} | {observed.Snippet}");
}

var chosen = results["other-marker"];
var start = cases.RootElement[2].GetProperty("start").GetString()!;
var end = cases.RootElement[2].GetProperty("end").GetString()!;
Check(!chosen.Body.Contains(start, StringComparison.Ordinal) && !chosen.Body.Contains(end, StringComparison.Ordinal),
    "marker collision");
Check(chosen.Highlight.Replace(start, "", StringComparison.Ordinal).Replace(end, "", StringComparison.Ordinal) == chosen.Body
    && chosen.Highlight.Split(start, StringSplitOptions.None).Length == 2, "incorrect reconstruction");
Check(results["literal-marker"].Highlight.Split("[[H]]", StringSplitOptions.None).Length == 3, "false marker");
Check(results["truncated"].Snippet == results["literal-ellipsis"].Snippet
    && results["truncated"].Body != results["literal-ellipsis"].Body, "ambiguous snippets");
Console.WriteLine("cross-check: literal marker retained, equal snippets from unequal sources");

static void Check(bool condition, string label)
{
    if (!condition) throw new InvalidOperationException(label);
}
