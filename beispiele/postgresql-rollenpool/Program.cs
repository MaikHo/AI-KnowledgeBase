using Npgsql;

var db = Environment.GetEnvironmentVariable("PGDATABASE");
if (db is null || !db.StartsWith("intake_lab", StringComparison.Ordinal)
    || Environment.GetEnvironmentVariable("ALLOW_DISPOSABLE_PG") != "1"
    || !int.TryParse(Environment.GetEnvironmentVariable("PGPORT"), out var port)
    || port is < 20000 or > 65535)
    throw new InvalidOperationException("Nur fuer den wegwerfbaren lokalen Testcluster.");

var options = new NpgsqlConnectionStringBuilder
{
    Host = "127.0.0.1",
    Port = port,
    Username = "pool_login",
    Database = db,
    Pooling = true,
    MinPoolSize = 0,
    MaxPoolSize = 1,
    Timeout = 5,
    CommandTimeout = 5,
    SslMode = SslMode.Disable
};
await using var dataSource = NpgsqlDataSource.Create(options.ConnectionString);
int firstPid;
await using (var first = await dataSource.OpenConnectionAsync())
{
    firstPid = (int)(await Scalar(first, "SELECT pg_backend_pid();"))!;
    await AssertLevel(first, null, "pool_login", "", "vor Projekt A");
    await using (var tx = await first.BeginTransactionAsync())
    {
        await Scalar(first, "SET LOCAL ROLE pool_proj_a;", tx);
        await AssertLevel(first, tx, "pool_proj_a", "mark-a", "Projekt A");
        await tx.CommitAsync();
    }
    await AssertLevel(first, null, "pool_login", "", "nach Commit, selbe Ausleihe");
}
Console.WriteLine("A: eigene Zeile; nach Commit keine Projektrolle");

await using (var second = await dataSource.OpenConnectionAsync())
{
    if (!Equals(firstPid, await Scalar(second, "SELECT pg_backend_pid();")))
        throw new InvalidOperationException("Keine Wiederverwendung desselben Backends");
    await AssertLevel(second, null, "pool_login", "", "zweite Ausleihe");
    await using (var tx = await second.BeginTransactionAsync())
    {
        await Scalar(second, "SET LOCAL ROLE pool_proj_b;", tx);
        await AssertLevel(second, tx, "pool_proj_b", "mark-b", "Projekt B");
        await tx.RollbackAsync();
    }
    await AssertLevel(second, null, "pool_login", "", "nach Rollback, selbe Ausleihe");
}
Console.WriteLine("B: gleiches Backend, nur eigene Zeile; nach Rollback keine Projektrolle");

await using (var third = await dataSource.OpenConnectionAsync())
{
    if (!Equals(firstPid, await Scalar(third, "SELECT pg_backend_pid();")))
        throw new InvalidOperationException("Keine Wiederverwendung beim dritten Ausleihen");
    await AssertLevel(third, null, "pool_login", "", "dritte Ausleihe");
}
Console.WriteLine("Dritte Ausleihe: gleiches Backend und keine sichtbare Projektzeile");

static async Task<object?> Scalar(NpgsqlConnection connection, string sql, NpgsqlTransaction? tx = null)
{
    await using var cmd = new NpgsqlCommand(sql, connection, tx);
    return await cmd.ExecuteScalarAsync();
}

static async Task AssertLevel(NpgsqlConnection connection, NpgsqlTransaction? tx,
    string role, string marker, string stage)
{
    var user = await Scalar(connection, "SELECT current_user::text;", tx);
    var visible = await Scalar(connection,
        "SELECT coalesce(string_agg(marker, ',' ORDER BY marker), '') FROM pool_scope;", tx);
    if (!Equals(role, user) || !Equals(marker, visible))
        throw new InvalidOperationException($"Rollen- oder Sichtbarkeitspruefung fehlgeschlagen: {stage}");
}
