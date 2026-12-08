using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

using var db = new SqliteConnection("Data Source=:memory:");
db.Open();
using (var version = db.CreateCommand())
{
    version.CommandText = "SELECT sqlite_version()";
    Console.WriteLine($"SQLite {version.ExecuteScalar()}");
}

Run("""
    CREATE VIRTUAL TABLE default_fts USING fts5(scope UNINDEXED, label UNINDEXED, body);
    CREATE VIRTUAL TABLE code_fts USING fts5(scope UNINDEXED, label UNINDEXED, body, tokenize="unicode61 tokenchars '-'");
    CREATE TABLE item(scope TEXT NOT NULL, code TEXT NOT NULL, label TEXT NOT NULL,
                      PRIMARY KEY (scope, code));
    INSERT INTO item VALUES ('team-a', 'OPS-17', 'exact'), ('team-b', 'OPS-17', 'foreign');
    """);
foreach (var (scope, label, body) in new[]
{
    ("team-a", "exact", "OPS-17"),
    ("team-a", "spaces", "OPS 17"),
    ("team-a", "unicode", "OPS‑17"),
    ("team-b", "foreign", "OPS-17")
})
foreach (string table in new[] { "default_fts", "code_fts" })
{
    using var insert = db.CreateCommand();
    insert.CommandText = $"INSERT INTO {table}(scope,label,body) VALUES($scope,$label,$body)";
    insert.Parameters.AddWithValue("$scope", scope);
    insert.Parameters.AddWithValue("$label", label);
    insert.Parameters.AddWithValue("$body", body);
    insert.ExecuteNonQuery();
}

string[] words = Find("default_fts", "team-a", "OPS");
Check("FTS Wort", words, ["exact", "spaces", "unicode"]);
string[] phrase = Find("default_fts", "team-a", "\"OPS-17\"");
Check("FTS Phrase", phrase, ["exact", "spaces", "unicode"]);
Check("FTS Bindestrich als Tokenbestandteil", Find("code_fts", "team-a", "\"OPS-17\""), ["exact"]);
Check("FTS Wort mit geändertem Tokenizer", Find("code_fts", "team-a", "OPS"), ["spaces", "unicode"]);
Check("ID in Team A", args.Contains("--mutate-use-fulltext") ? phrase : Exact("team-a", "ops-17"), ["exact"]);
Check("Gleiche ID in Team B", Exact("team-b", "OPS-17"), ["foreign"]);
Check("Andere Schreibweise ohne Bindestrich", Exact("team-a", "OPS 17"), []);
Check("Keine ID aus typografischem Bindestrich", Exact("team-a", "OPS‑17"), []);

try
{
    _ = Find("default_fts", "team-a", "OPS-17");
    throw new InvalidOperationException("Unquotierte MATCH-Grammatik sollte abgelehnt werden");
}
catch (SqliteException ex) when (ex.SqliteErrorCode == 1)
{
    Console.WriteLine("OK MATCH-Parameter ohne Phrasenquotierung: SQLite-Fehler");
}

void Run(string sql)
{
    using var command = db.CreateCommand();
    command.CommandText = sql;
    command.ExecuteNonQuery();
}

string[] Find(string table, string scope, string query) =>
    Read($"SELECT label FROM {table} WHERE scope=$scope AND {table} MATCH $input ORDER BY label", scope, query);

string[] Exact(string scope, string input) =>
    Regex.IsMatch(input, @"\A[A-Za-z]{3}-[0-9]{1,6}\z", RegexOptions.CultureInvariant)
        ? Read("SELECT label FROM item WHERE scope=$scope AND code=$input ORDER BY label", scope, input.ToUpperInvariant())
        : [];

string[] Read(string sql, string scope, string query)
{
    using var command = db.CreateCommand();
    command.CommandText = sql;
    command.Parameters.AddWithValue("$scope", scope);
    command.Parameters.AddWithValue("$input", query);
    using var rows = command.ExecuteReader();
    var labels = new List<string>();
    while (rows.Read()) labels.Add(rows.GetString(0));
    return labels.ToArray();
}

static void Check(string name, string[] actual, string[] expected)
{
    if (!actual.SequenceEqual(expected))
        throw new InvalidOperationException($"{name}: erwartet [{string.Join(",", expected)}], erhalten [{string.Join(",", actual)}]");
    Console.WriteLine($"OK {name}: [{string.Join(",", actual)}]");
}
