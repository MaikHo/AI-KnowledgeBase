using System.Diagnostics;
using Microsoft.Data.Sqlite;

internal static class BusyTimeoutProbe
{
    public static void Run()
    {
        var root = Directory.CreateTempSubdirectory("kb-busy-");
        try
        {
            var file = Path.Combine(root.FullName, "probe.sqlite");
            using var holder = new SqliteConnection($"Data Source={file};Pooling=False");
            using var contender = new SqliteConnection($"Data Source={file};Pooling=False;Default Timeout=1");
            holder.Open();
            contender.Open();
            Require((string?)Scalar(holder, "PRAGMA journal_mode=WAL") == "wal", "WAL mode");
            Scalar(holder, "CREATE TABLE item(value INTEGER NOT NULL)");
            Scalar(holder, "INSERT INTO item VALUES(1)");
            Console.WriteLine($"sqlite={Scalar(holder, "SELECT sqlite_version()")}");
            // Deliberately keep the lock throughout both failure profiles.
            using var holdingTransaction = holder.BeginTransaction(deferred: false);
            foreach (var busyMs in new[] { 0, 1800 })
            {
                Scalar(contender, $"PRAGMA busy_timeout={busyMs}");
                Require((long?)Scalar(contender, "PRAGMA busy_timeout") == busyMs, "busy timeout readback");
                using var write = contender.CreateCommand();
                write.CommandText = "UPDATE item SET value=2";
                Require(write.CommandTimeout == 1, "command timeout readback");
                var clock = Stopwatch.StartNew();
                try
                {
                    write.ExecuteNonQuery();
                    throw new InvalidOperationException("Competing write must not succeed while the lock is held.");
                }
                catch (SqliteException error) when (error.SqliteErrorCode == 5)
                {
                    clock.Stop();
                    Console.WriteLine($"busy_ms={busyMs} command_s={write.CommandTimeout} sqlite_code={error.SqliteErrorCode} extended={error.SqliteExtendedErrorCode} elapsed_ms={clock.Elapsed.TotalMilliseconds:F0}");
                }
            }
            Require((long?)Scalar(contender, "SELECT value FROM item") == 1, "no competing write committed");
            holdingTransaction.Rollback();
            Scalar(contender, "UPDATE item SET value=3");
            Require((long?)Scalar(holder, "SELECT value FROM item") == 3, "write succeeds after release");
            Console.WriteLine("unchanged_while_locked=true write_after_release=true");
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static object? Scalar(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
