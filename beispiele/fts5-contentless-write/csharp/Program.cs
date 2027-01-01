using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

var root = args.Single();
using var spec = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "queries.json")));
var lines = new List<string>();
foreach (var profile in spec.RootElement.GetProperty("profiles").EnumerateArray())
{
    foreach (var test in spec.RootElement.GetProperty("cases").EnumerateArray())
    {
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        Execute(db, $"CREATE VIRTUAL TABLE ft USING fts5(title, body, {profile[1].GetString()})");
        Execute(db, "INSERT INTO ft(rowid,title,body) VALUES(1,'orchid','violet')");
        string status;
        using (var transaction = db.BeginTransaction())
        {
            try
            {
                using var cmd = db.CreateCommand();
                cmd.Transaction = transaction;
                cmd.CommandText = test[1].GetString()!;
                cmd.ExecuteNonQuery();
                transaction.Commit();
                status = "OK";
            }
            catch (SqliteException error)
            {
                transaction.Rollback();
                status = $"ERROR:{error.SqliteErrorCode}";
            }
        }
        var terms = new List<string>();
        foreach (var term in spec.RootElement.GetProperty("terms").EnumerateArray())
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT rowid, title, body FROM ft WHERE ft MATCH $term ORDER BY rowid";
            cmd.Parameters.AddWithValue("$term", term.GetString()!);
            using var reader = cmd.ExecuteReader();
            var rows = new List<string>();
            while (reader.Read())
            {
                var values = Enumerable.Range(0, reader.FieldCount).Select(i =>
                    reader.IsDBNull(i) ? "NULL" : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture));
                rows.Add(string.Join(",", values));
            }
            terms.Add($"{term.GetString()}:{string.Join(";", rows)}");
        }
        if (test[0].GetString() == "secure-delete-config")
        {
            using var setting = db.CreateCommand();
            setting.CommandText = "SELECT v FROM ft_config WHERE k='secure-delete'";
            terms.Add($"config:{setting.ExecuteScalar() ?? "absent"}");
        }
        lines.Add($"{profile[0].GetString()}/{test[0].GetString()}={status}|{string.Join("|", terms)}");
    }
}
var actual = string.Join("\n", lines) + "\n";
if (actual != File.ReadAllText(Path.Combine(root, "expected-3.53.3.txt")))
    throw new InvalidOperationException(actual);
Console.Write(actual);
using var versionDb = new SqliteConnection("Data Source=:memory:");
versionDb.Open();
using var version = versionDb.CreateCommand();
version.CommandText = "SELECT sqlite_version()";
Console.Error.WriteLine($"SQLite {version.ExecuteScalar()}");

static void Execute(SqliteConnection db, string sql)
{
    using var cmd = db.CreateCommand();
    cmd.CommandText = sql;
    cmd.ExecuteNonQuery();
}
