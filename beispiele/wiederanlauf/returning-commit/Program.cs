using Microsoft.Data.Sqlite;

static void Check(bool condition)
{
    if (!condition) throw new InvalidOperationException("contract violated");
}

static void Execute(SqliteConnection connection, string sql)
{
    using var command = connection.CreateCommand();
    command.CommandText = sql;
    command.ExecuteNonQuery();
}

static long Visible(SqliteConnection connection)
{
    using var command = connection.CreateCommand();
    command.CommandText = "SELECT COUNT(*) FROM task WHERE owner='A'";
    return (long)command.ExecuteScalar()!;
}

static string Run(string mode)
{
    string directory = Directory.CreateTempSubdirectory("returning-").FullName;
    try
    {
        var settings = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory, "queue.db"),
            Pooling = false,
            DefaultTimeout = 1
        };
        using var a = new SqliteConnection(settings.ToString());
        using var b = new SqliteConnection(settings.ToString());
        a.Open();
        b.Open();
        Execute(a, "PRAGMA journal_mode=WAL");
        Execute(a, "CREATE TABLE task(id INTEGER PRIMARY KEY, owner TEXT)");
        Execute(a, "INSERT INTO task VALUES(1,NULL),(2,NULL)");
        Execute(a, "BEGIN IMMEDIATE");
        using var command = a.CreateCommand();
        if (mode == "select")
        {
            Execute(a, "UPDATE task SET owner='A'");
            command.CommandText = "SELECT id FROM task ORDER BY id";
            using var select = command.ExecuteReader();
            Check(select.Read() && select.GetInt64(0) == 1 && Visible(b) == 0);
            Execute(a, "COMMIT");
            Check(Visible(b) == 2 && select.Read() && select.GetInt64(0) == 2 && !select.Read());
            return "select: commit=ok, witness=2, remaining=1";
        }
        command.CommandText = "UPDATE task SET owner='A' RETURNING id";
        using var reader = command.ExecuteReader();
        Check(reader.Read());
        long first = reader.GetInt64(0);
        Check(first is 1 or 2 && Visible(b) == 0);
        if (mode == "drain")
        {
            try
            {
                Execute(a, "COMMIT");
                throw new InvalidOperationException("commit unexpectedly succeeded with active write");
            }
            catch (SqliteException error)
            {
                Check(error.SqliteErrorCode == 5); // SQLITE_BUSY
            }
            Check(Visible(b) == 0);
            Check(reader.Read() && reader.GetInt64(0) == 3 - first && !reader.Read());
            reader.Close();
            Execute(a, "COMMIT");
            Check(Visible(b) == 2);
            return "drain: read=1, commit=BUSY, witness=0, remaining=1, retry=ok, witness=2";
        }
        if (mode == "last-row")
        {
            Check(reader.Read() && reader.GetInt64(0) == 3 - first && Visible(b) == 0);
            try
            {
                Execute(a, "COMMIT");
                throw new InvalidOperationException("commit unexpectedly succeeded before Read=false");
            }
            catch (SqliteException error)
            {
                Check(error.SqliteErrorCode == 5);
            }
            Check(Visible(b) == 0 && !reader.Read());
            reader.Close();
            Execute(a, "COMMIT");
            Check(Visible(b) == 2);
            return "last-row: read=2, commit=BUSY, witness=0, end, retry=ok, witness=2";
        }
        reader.Close();
        if (mode == "close")
        {
            Execute(a, "COMMIT");
            Check(Visible(b) == 2);
            return "close: read=1, close, commit=ok, witness=2";
        }
        Execute(a, "ROLLBACK");
        Check(Visible(b) == 0);
        return "rollback: read=1, close, rollback=ok, witness=0";
    }
    finally { Directory.Delete(directory, recursive: true); }
}

using (var version = new SqliteConnection("Data Source=:memory:"))
{
    version.Open();
    using var command = version.CreateCommand();
    command.CommandText = "SELECT sqlite_version()";
    Console.WriteLine($"SQLite {command.ExecuteScalar()}");
}
foreach (string mode in new[] { "drain", "last-row", "close", "select", "rollback" })
    Console.WriteLine(Run(mode));
