using Microsoft.Data.Sqlite;
using SQLitePCL;

const string Num = "WITH RECURSIVE n(i) AS (VALUES(1) UNION ALL SELECT i+1 FROM n WHERE i<100) SELECT i FROM n";
using var db = Open();
using var other = Open();
using (var version = Command(db,"SELECT sqlite_version()")) Console.Error.WriteLine($"SQLite {version.ExecuteScalar()}");
raw.sqlite3_interrupt(db.Handle!);
Require(Scalar(db,"SELECT 100") == 100);
Console.WriteLine("idle: next=100");
// A provider-level Cancel is not the native interrupt API in this version.
using (var command = Command(db,Num))
using (var reader = command.ExecuteReader())
{
    Require(reader.Read() && reader.GetInt64(0)==1);
    command.Cancel();
    Require(reader.Read() && reader.GetInt64(0)==2);
    Console.Error.WriteLine("command-cancel: next=2");
}
using (var command = Command(db,Num))
using (var a = command.ExecuteReader())
{
    Require(a.Read() && a.GetInt64(0)==1);
    raw.sqlite3_interrupt(db.Handle!);
    Require(Scalar(other,"SELECT 42")==42);
    Interrupt(() => Scalar(db,Num));
    Interrupt(() => a.Read());
}
Require(Scalar(db,"SELECT 42")==42);
Console.WriteLine("active: first=1 other=42 new=9 original=9 after=42");
Exec(db,"CREATE TABLE t(x INTEGER)");
Exec(db,"BEGIN"); Exec(db,"INSERT INTO t VALUES(7)");
using (var command = Command(db,Num))
using (var a = command.ExecuteReader())
{
    Require(a.Read() && a.GetInt64(0)==1);
    raw.sqlite3_interrupt(db.Handle!);
    Interrupt(() => a.Read());
    Require(raw.sqlite3_get_autocommit(db.Handle!)==0);
}
Exec(db,"COMMIT");
Require(Scalar(db,"SELECT count(*) FROM t")==1 && Scalar(db,"SELECT x FROM t")==7);
Console.WriteLine("select: interrupted=9 transaction=active committed=7");
Exec(db,"BEGIN"); Exec(db,"INSERT INTO t VALUES(8)");
var calls = new List<long>();
// Only interrupt on the other thread; the connection is owned by this thread.
db.CreateFunction<long,long>("stop_at",i=>{
    calls.Add(i);
    if(i==2) { var handle = db.Handle!; var t = new Thread(()=>raw.sqlite3_interrupt(handle)); t.Start(); t.Join(); }
    return i;
});
Interrupt(() => Exec(db,"INSERT INTO t "+Num.Replace("SELECT i FROM n","SELECT stop_at(i) FROM n")));
Require(raw.sqlite3_get_autocommit(db.Handle!)!=0 && calls.SequenceEqual(new long[]{1,2}));
Require(Scalar(db,"SELECT count(*) FROM t")==1 && Scalar(db,"SELECT x FROM t")==7);
Console.WriteLine("dml: interrupted=9 callbacks=1,2 transaction=rolled-back remaining=7");

static SqliteConnection Open() { var c=new SqliteConnection("Data Source=:memory:;Pooling=False");c.Open();return c; }
static SqliteCommand Command(SqliteConnection c,string sql) { var cmd=c.CreateCommand();cmd.CommandText=sql;return cmd; }
static long Scalar(SqliteConnection c,string sql) { using var cmd=Command(c,sql); return Convert.ToInt64(cmd.ExecuteScalar()); }
static void Exec(SqliteConnection c,string sql) { using var cmd=Command(c,sql);cmd.ExecuteNonQuery(); }
static void Interrupt(Action action) { try { action(); } catch(SqliteException ex) when(ex.SqliteErrorCode==9) { return; } throw new Exception("Expected SQLITE_INTERRUPT"); }
static void Require(bool good) { if(!good) throw new Exception("Unexpected SQLite state"); }
