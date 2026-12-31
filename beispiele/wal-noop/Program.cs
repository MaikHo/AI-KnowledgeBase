using Microsoft.Data.Sqlite;

static void Check(bool ok)
{
    if (!ok) throw new InvalidOperationException("WAL contract violated");
}
static object Scalar(SqliteConnection db, string sql)
{
    using var cmd = db.CreateCommand();
    cmd.CommandText = sql;
    return cmd.ExecuteScalar()!;
}
static void Execute(SqliteConnection db, string sql)
{
    using var cmd = db.CreateCommand();
    cmd.CommandText = sql;
    cmd.ExecuteNonQuery();
}
static (long, long, long) Checkpoint(SqliteConnection db, string mode)
{
    using var cmd = db.CreateCommand();
    cmd.CommandText = "PRAGMA main.wal_checkpoint" + (mode.Length == 0 ? "" : "(" + mode + ")");
    using var reader = cmd.ExecuteReader();
    Check(reader.Read());
    var result = (reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2));
    Check(!reader.Read());
    return result;
}
static void Run(string mode, bool wal, bool first)
{
    string directory = Directory.CreateTempSubdirectory("wal-noop-").FullName;
    try
    {
        string path = Path.Combine(directory, "probe.db");
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder
        { DataSource = path, Pooling = false }.ToString());
        db.Open();
        if (first) Console.WriteLine("SQLite " + Scalar(db, "SELECT sqlite_version()"));
        Check((string)Scalar(db, "PRAGMA journal_mode=" + (wal ? "WAL" : "DELETE")) == (wal ? "wal" : "delete"));
        Execute(db, "PRAGMA wal_autocheckpoint=0");
        Execute(db, "CREATE TABLE marker(value INTEGER)");
        Execute(db, "INSERT INTO marker VALUES (1)");
        if (wal) Check(Checkpoint(db, "TRUNCATE") == (0L, 0L, 0L));
        byte[] before = File.ReadAllBytes(path);
        Execute(db, "UPDATE marker SET value=2");
        Check((long)Scalar(db, "SELECT value FROM marker") == 2);
        if (wal) Check(before.SequenceEqual(File.ReadAllBytes(path)));
        byte[] committed = File.ReadAllBytes(path);
        var (status, frames, copied) = Checkpoint(db, mode);
        bool changed = !committed.SequenceEqual(File.ReadAllBytes(path));
        if (!wal) Check((status, frames, copied, changed) == (0L, -1L, -1L, false));
        else if (mode.Equals("noop", StringComparison.OrdinalIgnoreCase))
            Check(status == 0 && frames > 0 && copied == 0 && !changed);
        else Check(status == 0 && frames > 0 && copied == frames && changed);
        Check((long)Scalar(db, "SELECT value FROM marker") == 2);
        Console.WriteLine($"{(mode.Length == 0 ? "omitted" : mode)} {(wal ? "WAL" : "DELETE")}: {status},{frames},{copied}; main_changed={(changed ? 1 : 0)}");
    }
    finally { Directory.Delete(directory, recursive: true); }
}
foreach (var mode in new[] { "NOOP", "noop", "NOOPP", "PASSIVE", "" }) Run(mode, true, mode == "NOOP");
Run("NOOP", false, false);
