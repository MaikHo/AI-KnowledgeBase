using Microsoft.Data.Sqlite;

const string schema = """
CREATE TABLE task(id INTEGER PRIMARY KEY);
CREATE TABLE immediate_note(id INTEGER PRIMARY KEY, task INTEGER NOT NULL REFERENCES task(id));
CREATE TABLE deferred_note(id INTEGER PRIMARY KEY, task INTEGER NOT NULL REFERENCES task(id) DEFERRABLE INITIALLY DEFERRED);
""";
string[] cases = ["per-connection", "enable-in-transaction", "immediate", "deferred-repair", "deferred-rollback", "deferred-valid"];
foreach (var name in cases)
{
    var dir = Directory.CreateTempSubdirectory("fk-ledger-");
    try
    {
        using var a = Open(Path.Combine(dir.FullName, "ledger.db"), true);
        using var b = Open(Path.Combine(dir.FullName, "ledger.db"), false);
        if (name=="per-connection") { using var version = Cmd(a,"SELECT sqlite_version()"); Console.Error.WriteLine($"SQLite {version.ExecuteScalar()}"); }
        Exec(a, schema);
        Require(Fk(a)==1 && Fk(b)==0);
        switch (name)
        {
            case "per-connection":
                Constraint(() => Exec(a, "INSERT INTO immediate_note VALUES(1,99)"));
                Exec(b, "INSERT INTO immediate_note VALUES(1,99)");
                Exec(b, "PRAGMA foreign_keys=ON");
                Require(Fk(b)==1 && Count(a,"immediate_note")==1 && Violations(a)==1);
                Console.WriteLine("per-connection A=on B=off orphan=1 after-enable=1 check=1");
                break;
            case "enable-in-transaction":
                using (var tx = b.BeginTransaction())
                {
                    Exec(b, "PRAGMA foreign_keys=ON", tx);
                    Require(Fk(b,tx)==0);
                    Exec(b, "INSERT INTO immediate_note VALUES(1,99)", tx);
                    tx.Commit();
                }
                Require(Count(a,"immediate_note")==1 && Violations(a)==1);
                Console.WriteLine("enable-in-transaction inside=off committed-orphan=1 check=1");
                break;
            case "immediate":
                using (var tx = a.BeginTransaction())
                {
                    Constraint(() => ReturnedId(a,"immediate_note",tx));
                    tx.Rollback();
                }
                Require(Count(b,"immediate_note")==0);
                Console.WriteLine("immediate RETURNING=constraint outside=0");
                break;
            default:
                using (var tx = a.BeginTransaction())
                {
                    Require(ReturnedId(a,"deferred_note",tx)==1 && Count(b,"deferred_note")==0);
                    if (name=="deferred-valid")
                    {
                        Exec(a,"INSERT INTO task VALUES(99)",tx);
                        tx.Commit();
                        Require(Count(b,"deferred_note")==1 && Violations(b)==0);
                        Console.WriteLine("deferred-valid returned=1 outside-before=0 commit=ok outside-after=1");
                        break;
                    }
                    Constraint(tx.Commit);
                    Require(Count(a,"deferred_note",tx)==1 && Count(b,"deferred_note")==0);
                    if (name=="deferred-repair")
                    {
                        Exec(a,"INSERT INTO task VALUES(99)",tx);
                        tx.Commit();
                        Require(Count(b,"deferred_note")==1 && Violations(b)==0);
                        Console.WriteLine("deferred-repair returned=1 failed-commit=constraint outside=0 repaired-commit=ok outside-after=1");
                    }
                    else
                    {
                        tx.Rollback();
                        Require(Count(b,"deferred_note")==0 && Violations(b)==0);
                        Console.WriteLine("deferred-rollback returned=1 failed-commit=constraint outside=0 rollback=ok outside-after=0");
                    }
                }
                break;
        }
    }
    finally { dir.Delete(recursive: true); }
}
static SqliteConnection Open(string path, bool enforce)
{
    var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource=path, ForeignKeys=enforce, Pooling=false }.ConnectionString);
    c.Open();
    return c;
}
static SqliteCommand Cmd(SqliteConnection c,string sql,SqliteTransaction? tx=null)
{
    var q=c.CreateCommand();q.CommandText=sql;q.Transaction=tx;return q;
}
static void Exec(SqliteConnection c,string sql,SqliteTransaction? tx=null)
{
    using var q=Cmd(c,sql,tx);q.ExecuteNonQuery();
}
static long Scalar(SqliteConnection c,string sql,SqliteTransaction? tx=null)
{
    using var q=Cmd(c,sql,tx);return (long)q.ExecuteScalar()!;
}
static long Count(SqliteConnection c,string table,SqliteTransaction? tx=null)=>Scalar(c,$"SELECT count(*) FROM {table}",tx);
static long Fk(SqliteConnection c,SqliteTransaction? tx=null)=>Scalar(c,"PRAGMA foreign_keys",tx);
static int Violations(SqliteConnection c)
{
    using var q=Cmd(c,"PRAGMA foreign_key_check");using var r=q.ExecuteReader();int n=0;while(r.Read())n++;return n;
}
static long ReturnedId(SqliteConnection c,string table,SqliteTransaction tx)
{
    using var q=Cmd(c,$"INSERT INTO {table} VALUES(1,99) RETURNING id",tx);
    using var r=q.ExecuteReader();Require(r.Read());long id=r.GetInt64(0);Require(!r.Read());return id;
}
static void Require(bool ok) { if(!ok) throw new Exception("Unexpected ledger state"); }
static void Constraint(Action action)
{
    try { action(); }
    catch(SqliteException ex) when(ex.SqliteExtendedErrorCode==787) { return; }
    throw new Exception("Expected SQLITE_CONSTRAINT_FOREIGNKEY");
}
