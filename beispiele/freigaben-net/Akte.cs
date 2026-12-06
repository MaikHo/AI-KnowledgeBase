using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;

sealed record Umfang(string Auftrag, int Revision, string Operation, string Ressource, string Text)
{
    // Eine feste, versionierte Host-Serialisierung; kein allgemeines kanonisches JSON.
    public byte[] Bytes() =>
        JsonSerializer.SerializeToUtf8Bytes(new object[] { "umfang-v1", Auftrag, Revision, Operation, Ressource, Text });
    public string Hash() => Convert.ToHexString(SHA256.HashData(Bytes()));
}

sealed class Akte(string datei, TimeProvider uhr)
{
    public const string Pruefer = "human:reviewer";
    public const string Worker = "service:worker";
    private long Jetzt => uhr.GetUtcNow().ToUnixTimeSeconds();

    private SqliteConnection Öffnen()
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = datei, DefaultTimeout = 5, Pooling = false
        }.ToString());
        db.Open();
        return db;
    }

    private static SqliteCommand Befehl(SqliteConnection db, string sql,
        SqliteTransaction? tx = null, params (string Name, object Wert)[] p)
    {
        var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var (name, wert) in p)
            cmd.Parameters.AddWithValue(name, wert);
        return cmd;
    }

    public void Init()
    {
        using var db = Öffnen();
        using var cmd = Befehl(db, """
            CREATE TABLE auftrag (id TEXT PRIMARY KEY, rev INTEGER NOT NULL, hash TEXT NOT NULL);
            CREATE TABLE freigabe (id TEXT PRIMARY KEY, auftrag TEXT NOT NULL, rev INTEGER NOT NULL,
                hash TEXT NOT NULL, geber TEXT NOT NULL, worker TEXT NOT NULL, bis INTEGER NOT NULL,
                verwendet INTEGER, widerrufen INTEGER);
            CREATE TABLE operation (id TEXT PRIMARY KEY, auftrag TEXT NOT NULL, rev INTEGER NOT NULL,
                umfang BLOB NOT NULL);
            """);
        cmd.ExecuteNonQuery();
    }

    public bool Vorschlagen(Umfang u)
    {
        using var db = Öffnen();
        using var cmd = Befehl(db, """
            INSERT INTO auftrag VALUES ($id, $rev, $hash)
            ON CONFLICT(id) DO UPDATE SET rev = excluded.rev, hash = excluded.hash
            WHERE excluded.rev > auftrag.rev
            """, null, ("$id", u.Auftrag), ("$rev", u.Revision), ("$hash", u.Hash()));
        return cmd.ExecuteNonQuery() == 1;
    }

    private static bool ImErlaubtenUmfang(Umfang u) =>
        u.Operation == "stage_note" && u.Ressource == "draft-1";

    // Ruft der menschliche Freigabekanal mit einer vom Host geprüften Identität auf.
    // Es gibt für den Modellkanal kein entsprechendes Werkzeug.
    public string? Freigeben(Umfang gesehen, string identitaet, int sekunden)
    {
        if (identitaet != Pruefer || sekunden is <= 0 or > 300 || !ImErlaubtenUmfang(gesehen))
            return null;
        var id = Guid.NewGuid().ToString("N");
        using var db = Öffnen();
        using var cmd = Befehl(db, """
            INSERT INTO freigabe (id, auftrag, rev, hash, geber, worker, bis)
            SELECT $id, id, rev, hash, $geber, $worker, $bis FROM auftrag
            WHERE id = $auftrag AND rev = $rev AND hash = $hash
            """, null, ("$id", id), ("$geber", identitaet), ("$worker", Worker),
            ("$bis", Jetzt + sekunden), ("$auftrag", gesehen.Auftrag), ("$rev", gesehen.Revision),
            ("$hash", gesehen.Hash()));
        return cmd.ExecuteNonQuery() == 1 ? id : null;
    }

    public bool Widerrufen(string id, string identitaet)
    {
        using var db = Öffnen();
        using var cmd = Befehl(db, """
            UPDATE freigabe SET widerrufen = $jetzt
            WHERE id = $id AND geber = $geber AND verwendet IS NULL AND widerrufen IS NULL
            """, null, ("$jetzt", Jetzt), ("$id", id), ("$geber", identitaet));
        return cmd.ExecuteNonQuery() == 1;
    }

    public bool Vormerken(string id, Umfang u, string identitaet, Action? absturzprobe = null)
    {
        if (identitaet != Worker || !ImErlaubtenUmfang(u))
            return false;
        using var db = Öffnen();
        using var tx = db.BeginTransaction(deferred: false);
        var jetzt = Jetzt;
        var hash = u.Hash();
        using var verbrauchen = Befehl(db, """
            UPDATE freigabe SET verwendet = $jetzt
            WHERE id = $id AND auftrag = $auftrag AND rev = $rev AND hash = $hash AND worker = $worker
                AND verwendet IS NULL AND widerrufen IS NULL AND bis > $jetzt
                AND EXISTS (SELECT 1 FROM auftrag WHERE id = $auftrag AND rev = $rev AND hash = $hash)
            """, tx, ("$id", id), ("$auftrag", u.Auftrag), ("$rev", u.Revision), ("$hash", hash),
            ("$worker", identitaet), ("$jetzt", jetzt));
        if (verbrauchen.ExecuteNonQuery() != 1)
            return false;
        absturzprobe?.Invoke(); // Ausschließlich für die synthetische Probe.
        using var speichern = Befehl(db, """
            INSERT INTO operation VALUES ($op, $auftrag, $rev, $umfang)
            ON CONFLICT(id) DO NOTHING
            """, tx, ("$op", hash), ("$auftrag", u.Auftrag), ("$rev", u.Revision), ("$umfang", u.Bytes()));
        if (speichern.ExecuteNonQuery() != 1)
            return false; // Dispose verwirft auch den Freigabeverbrauch.
        tx.Commit();
        return true;
    }

    public (long Verbraucht, long Operationen) Befund()
    {
        using var db = Öffnen();
        using var cmd = Befehl(db, """
            SELECT (SELECT COUNT(*) FROM freigabe WHERE verwendet IS NOT NULL),
                   (SELECT COUNT(*) FROM operation)
            """);
        using var reader = cmd.ExecuteReader();
        reader.Read();
        return (reader.GetInt64(0), reader.GetInt64(1));
    }

    public byte[]? GespeicherterUmfang(Umfang u)
    {
        using var db = Öffnen();
        using var cmd = Befehl(db, """
            SELECT umfang FROM operation WHERE id = $id AND auftrag = $auftrag AND rev = $rev
            """, null, ("$id", u.Hash()), ("$auftrag", u.Auftrag), ("$rev", u.Revision));
        return cmd.ExecuteScalar() as byte[];
    }

    public string SqliteVersion()
    {
        using var db = Öffnen();
        return db.ServerVersion;
    }
}
