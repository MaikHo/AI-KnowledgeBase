using Microsoft.Data.Sqlite;

if (args is ["--busy-timeout"])
{
    BusyTimeoutProbe.Run();
    return;
}

static void Check(bool ok)
{
    if (!ok) throw new InvalidOperationException("Checkpoint contract violated.");
}
var root = Directory.CreateTempSubdirectory("kb-wal-");
try
{
    var db = Path.Combine(root.FullName, "probe.db");
    using var writer = new SqliteConnection($"Data Source={db};Pooling=False");
    using var reader = new SqliteConnection($"Data Source={db};Pooling=False");
    writer.Open();
    reader.Open();

    static object? Sql(SqliteConnection connection, string statement)
    {
        using var command = connection.CreateCommand();
        command.CommandText = statement;
        return command.ExecuteScalar();
    }

    (long busy, long log, long done) Checkpoint(string mode)
    {
        using var command = writer.CreateCommand();
        command.CommandText = $"PRAGMA wal_checkpoint({mode})";
        using var result = command.ExecuteReader();
        Check(result.Read());
        return (result.GetInt64(0), result.GetInt64(1), result.GetInt64(2));
    }

    Check((string?)Sql(writer, "PRAGMA journal_mode=WAL") == "wal");
    Sql(writer, "PRAGMA wal_autocheckpoint=0");
    Sql(writer, "PRAGMA busy_timeout=0");
    Sql(writer, "CREATE TABLE item(value INTEGER NOT NULL)");
    Sql(writer, "INSERT INTO item VALUES(1)");
    Check(Checkpoint("TRUNCATE") == (0L, 0L, 0L));
    Sql(reader, "BEGIN");
    Check((long?)Sql(reader, "SELECT value FROM item") == 1);
    Sql(writer, "UPDATE item SET value=2");
    Check((long?)Sql(writer, "SELECT value FROM item") == 2);
    Check((long?)Sql(reader, "SELECT value FROM item") == 1);
    var (busy, log, done) = Checkpoint("PASSIVE");
    Check(busy == 0 && log > done && done >= 0);
    Console.WriteLine("snapshot=pinned active_writer_commit=visible passive_partial=true");
    Check(Checkpoint("TRUNCATE").busy == 1);
    Console.WriteLine("truncate_with_reader=busy");
    Sql(reader, "COMMIT");
    Check(Checkpoint("TRUNCATE") == (0L, 0L, 0L));
    Check((long?)Sql(reader, "SELECT value FROM item") == 2);
    Console.WriteLine("truncate_after_reader=complete new_value=2");
    Console.WriteLine($"sqlite={Sql(writer, "SELECT sqlite_version()")}");
}
finally
{
    root.Delete(recursive: true);
}
