using Microsoft.Data.Sqlite;

var queries = new (string Name, string Query)[] {
    ("word", "alpha"), ("phrase", "\"alpha beta\""),
    ("near", "NEAR(alpha beta, 1)"), ("title", "title:alpha"),
    ("and", "alpha AND beta"),
};
var rows = new (long Id, string Title, string Body)[] {
    (1, "beta filler", "alpha filler"), (2, "alpha beta", "alpha alpha filler"),
    (3, "filler", "beta filler"),
};
var lines = new List<string>();
foreach (var stored in new[] { true, false })
foreach (var detail in new[] { "full", "column", "none" })
{
    using var db = new SqliteConnection("Data Source=:memory:");
    db.Open();
    var suffix = stored ? "" : ", content=''";
    using (var create = db.CreateCommand())
    {
        create.CommandText = $"CREATE VIRTUAL TABLE ft USING fts5(title, body, detail={detail}{suffix})";
        create.ExecuteNonQuery();
    }
    foreach (var row in rows)
    {
        using var insert = db.CreateCommand();
        insert.CommandText = "INSERT INTO ft(rowid,title,body) VALUES($id,$title,$body)";
        insert.Parameters.AddWithValue("$id", row.Id);
        insert.Parameters.AddWithValue("$title", row.Title);
        insert.Parameters.AddWithValue("$body", row.Body);
        insert.ExecuteNonQuery();
    }
    var result = new List<string>();
    foreach (var (name, query) in queries)
    {
        try
        {
            using var command = Query(db, "SELECT rowid FROM ft WHERE ft MATCH $q ORDER BY rowid", query);
            using var reader = command.ExecuteReader();
            var ids = new List<long>();
            while (reader.Read()) ids.Add(reader.GetInt64(0));
            result.Add($"{name}={string.Join(",", ids)}");
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 1 && ex.Message.Contains("not supported", StringComparison.Ordinal))
        {
            result.Add($"{name}=SQLITE_ERROR");
        }
    }
    var highlights = new List<string>();
    var snippets = new List<string>();
    var scores = new List<double>();
    var idsSeen = new List<long>();
    using (var command = Query(db, "SELECT rowid,highlight(ft,1,'[',']'),snippet(ft,1,'[',']','...',5),bm25(ft) FROM ft WHERE ft MATCH $q ORDER BY rowid", "alpha"))
    using (var reader = command.ExecuteReader())
    {
        while(reader.Read())
        {
            idsSeen.Add(reader.GetInt64(0));
            highlights.Add(reader.IsDBNull(1) ? "NULL" : reader.GetString(1));
            snippets.Add(reader.IsDBNull(2) ? "NULL" : reader.GetString(2));
            scores.Add(reader.GetDouble(3));
        }
    }
    if (!idsSeen.SequenceEqual(new long[] {1, 2})) throw new InvalidOperationException("Auxiliary rows differ");
    var expectedScores = new[] { -1e-6, -1.4915254237288137e-6 };
    for (var i = 0; i < scores.Count; i++)
    {
        if (!stored && detail != "full")
        {
            if (scores[i] != 0) throw new InvalidOperationException("Expected zero score");
        }
        else if (!(Math.Abs(scores[i] - expectedScores[i]) < 1e-14))
            throw new InvalidOperationException("Unexpected numeric score");
    }
    result.Add($"highlight={string.Join(",", highlights)}");
    result.Add($"snippet={string.Join(",", snippets)}");
    result.Add("bm25=" + (scores.All(score => score == 0) ? "zero,zero" : "negative,distinct"));
    using var top = Query(db, "SELECT rowid FROM ft WHERE ft MATCH $q ORDER BY bm25(ft),rowid LIMIT 1", "alpha");
    result.Add($"top1={top.ExecuteScalar()}");
    lines.Add((stored ? "stored" : "contentless") + "/" + detail + " | " + string.Join(" | ", result));
}
var actual = string.Join("\n", lines) + "\n";
if (actual != File.ReadAllText(args.Single())) throw new InvalidOperationException(actual);
Console.Write(actual);
using var versionDb = new SqliteConnection("Data Source=:memory:");
versionDb.Open();
using var version = versionDb.CreateCommand();
version.CommandText = "SELECT sqlite_version()";
Console.Error.WriteLine($"SQLite {version.ExecuteScalar()}");

static SqliteCommand Query(SqliteConnection db, string sql, string query)
{
    var command = db.CreateCommand();
    command.CommandText = sql;
    command.Parameters.AddWithValue("$q", query);
    return command;
}
