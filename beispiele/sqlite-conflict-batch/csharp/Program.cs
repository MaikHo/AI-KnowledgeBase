using Microsoft.Data.Sqlite;
using SQLitePCL;

// Shared expectations with probe.py. Each case owns a separate database.
var profiles = new (string Label, string Mode, string? Action, int Error,
    (string,string,int) Before, (string,string,int) After)[]
{
    ("abort", "ABORT", "COMMIT", 2067, ("1,9", "1", 1), ("1,9", "1,9", 0)),
    ("fail-commit", "FAIL", "COMMIT", 2067, ("1,2,9", "1", 1), ("1,2,9", "1,2,9", 0)),
    ("fail-rollback", "FAIL", "ROLLBACK", 2067, ("1,2,9", "1", 1), ("1", "1", 0)),
    ("rollback", "ROLLBACK", null, 2067, ("1", "1", 0), ("1", "1", 0)),
    ("ignore", "IGNORE", "COMMIT", 0, ("1,2,4,9", "1", 1), ("1,2,4,9", "1,2,4,9", 0)),
    ("replace", "REPLACE", "COMMIT", 0, ("2,3,4,9", "1", 1), ("2,3,4,9", "2,3,4,9", 0)),
    ("autocommit-fail", "FAIL", null, 2067, ("1,2", "1,2", 0), ("1,2", "1,2", 0))
};
foreach (var p in profiles)
{
    var dir = Directory.CreateTempSubdirectory("sqlite-conflict-");
    try
    {
        using var a = Open(Path.Combine(dir.FullName, "probe.db"));
        using var b = Open(Path.Combine(dir.FullName, "probe.db"));
        if (p.Label == "abort") Console.Error.WriteLine($"SQLite {Scalar(a, "SELECT sqlite_version()")}");
        Exec(a, "CREATE TABLE ledger(id INTEGER PRIMARY KEY, key TEXT UNIQUE)");
        Exec(a, "INSERT INTO ledger VALUES(1,'existing')");
        if (p.Label != "autocommit-fail")
        {
            Exec(a, "BEGIN");
            Exec(a, "INSERT INTO ledger VALUES(9,'earlier')");
        }

        int code = 0;
        try
        {
            // Fixed SQL keywords from the local profile list, not user input.
            Exec(a, $"INSERT OR {p.Mode} INTO ledger VALUES (2,'new'),(3,'existing'),(4,'later')");
        }
        catch (SqliteException ex) { code = ex.SqliteExtendedErrorCode; }
        if (code != p.Error) throw new InvalidOperationException($"{p.Label}: result {code}, expected {p.Error}");
        Console.WriteLine($"{p.Label} result={code}");
        Observe(a, b, p.Label + " before", p.Before);
        if (p.Action is not null) Exec(a, p.Action);
        Observe(a, b, p.Label + " after", p.After);
    }
    finally { dir.Delete(recursive: true); }
}
static SqliteConnection Open(string path)
{
    var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ConnectionString);
    c.Open();
    return c;
}
static object Scalar(SqliteConnection c, string sql)
{
    using var q = c.CreateCommand();
    q.CommandText = sql;
    return q.ExecuteScalar()!;
}
static void Exec(SqliteConnection c, string sql)
{
    using var q = c.CreateCommand();
    q.CommandText = sql;
    q.ExecuteNonQuery();
}
static string Ids(SqliteConnection c)
{
    using var q = c.CreateCommand();
    q.CommandText = "SELECT id FROM ledger ORDER BY id";
    using var r = q.ExecuteReader();
    var ids = new List<long>();
    while (r.Read()) ids.Add(r.GetInt64(0));
    return string.Join(",", ids);
}
static void Observe(SqliteConnection a, SqliteConnection b, string label, (string,string,int) expected)
{
    var result = (Ids(a), Ids(b), raw.sqlite3_get_autocommit(a.Handle) == 0 ? 1 : 0);
    if (result != expected) throw new InvalidOperationException($"{label}: got {result}, expected {expected}");
    Console.WriteLine($"{label} A={result.Item1} B={result.Item2} active={result.Item3}");
}
