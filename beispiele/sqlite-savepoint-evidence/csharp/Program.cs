using Microsoft.Data.Sqlite;
using SQLitePCL;

foreach(var kind in new[]{"inner","root","rewind","deferred"})
{
    var dir=Directory.CreateTempSubdirectory("sqlite-savepoint-");
    try
    {
        using var a=Open(Path.Combine(dir.FullName,"probe.db"));
        using var b=Open(Path.Combine(dir.FullName,"probe.db"));
        if(kind=="inner") Console.Error.WriteLine($"SQLite {Scalar(a,"SELECT sqlite_version()")}");
        Exec(a,"CREATE TABLE ledger(id INTEGER PRIMARY KEY)");
        Exec(a,"PRAGMA foreign_keys=ON");
        Exec(a,"CREATE TABLE child(id INTEGER PRIMARY KEY REFERENCES ledger(id) DEFERRABLE INITIALLY DEFERRED)");
        switch(kind)
        {
            case "inner":
                Exec(a,"BEGIN"); Exec(a,"SAVEPOINT step"); Exec(a,"INSERT INTO ledger VALUES(1)"); Exec(a,"RELEASE step");
                Observe(a,b,"inner release",(1,0,1));
                Exec(a,"ROLLBACK"); Observe(a,b,"outer rollback",(0,0,0));
                break;
            case "root":
                Exec(a,"SAVEPOINT root"); Exec(a,"INSERT INTO ledger VALUES(1)"); Exec(a,"RELEASE root");
                Observe(a,b,"root release",(1,1,0));
                break;
            case "rewind":
                Exec(a,"SAVEPOINT root"); Exec(a,"INSERT INTO ledger VALUES(1)");
                Exec(a,"SAVEPOINT step"); Exec(a,"INSERT INTO ledger VALUES(2)"); Exec(a,"ROLLBACK TO step");
                Observe(a,b,"rewind once",(1,0,1));
                Exec(a,"INSERT INTO ledger VALUES(3)"); Exec(a,"ROLLBACK TO step");
                Observe(a,b,"rewind again",(1,0,1));
                Exec(a,"RELEASE step"); Exec(a,"RELEASE root");
                Observe(a,b,"root after rewind",(1,1,0));
                break;
            default:
                Exec(a,"SAVEPOINT root"); Exec(a,"SAVEPOINT step"); Exec(a,"INSERT INTO child VALUES(1)");
                Exec(a,"RELEASE step"); Observe(a,b,"deferred inner",(1,0,1),"child");
                try { Exec(a,"RELEASE root"); throw new InvalidOperationException("Expected deferred FK failure."); }
                catch(SqliteException ex) when(ex.SqliteExtendedErrorCode==787) { Console.WriteLine("deferred root error=787"); }
                Observe(a,b,"after failed release",(1,0,1),"child");
                Exec(a,"INSERT INTO ledger VALUES(1)"); Exec(a,"RELEASE root");
                Observe(a,b,"repaired root",(1,1,0),"child");
                break;
        }
    }
    finally { dir.Delete(recursive:true); }
}
static SqliteConnection Open(string path)
{
    var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,Pooling=false}.ConnectionString);
    c.Open(); return c;
}
static object Scalar(SqliteConnection c,string sql) { using var q=c.CreateCommand();q.CommandText=sql;return q.ExecuteScalar()!; }
static void Exec(SqliteConnection c,string sql) { using var q=c.CreateCommand();q.CommandText=sql;q.ExecuteNonQuery(); }
static void Observe(SqliteConnection a,SqliteConnection b,string label,(long,long,int) expected,string table="ledger")
{
    var result=((long)Scalar(a,$"SELECT count(*) FROM {table}"),(long)Scalar(b,$"SELECT count(*) FROM {table}"),raw.sqlite3_get_autocommit(a.Handle)==0?1:0);
    if(result!=expected) throw new InvalidOperationException($"{label}: got {result}, expected {expected}");
    Console.WriteLine($"{label} A={result.Item1} B={result.Item2} active={result.Item3}");
}
