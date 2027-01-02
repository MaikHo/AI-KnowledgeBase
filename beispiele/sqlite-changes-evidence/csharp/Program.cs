using Microsoft.Data.Sqlite;

const string Schema = """
CREATE TABLE task(id INTEGER PRIMARY KEY, state TEXT NOT NULL);
CREATE TABLE audit(old_state TEXT, new_state TEXT);
INSERT INTO task VALUES(1,'pending');
CREATE TRIGGER task_audit AFTER UPDATE ON task BEGIN
    INSERT INTO audit VALUES(OLD.state,NEW.state);
END;
CREATE VIEW task_view AS SELECT id,state FROM task;
CREATE TRIGGER view_update INSTEAD OF UPDATE ON task_view BEGIN
    UPDATE task SET state=NEW.state WHERE id=OLD.id;
END;
""";
const string Cas = "UPDATE task SET state='running' WHERE id=1 AND state='pending'";
foreach (var kind in new[] {"same-value","guarded-noop","cas","rollback","view","replay"})
{
    var dir = Directory.CreateTempSubdirectory("sqlite-count-");
    try
    {
        using var a = Open(Path.Combine(dir.FullName,"test.db"));
        using var b = Open(Path.Combine(dir.FullName,"test.db"));
        if (kind == "same-value") Console.Error.WriteLine($"SQLite {Scalar(a,"SELECT sqlite_version()")}");
        Exec(a, Schema);
        Require(Snapshot(a) == ("pending",0L) && Snapshot(b) == ("pending",0L));
        switch (kind)
        {
            case "same-value":
                Observed(a,b,kind,"UPDATE task SET state='pending' WHERE id=1",
                    (1,1,2,"pending",1,"pending",1));
                Require((long)Scalar(a,"SELECT old_state=new_state FROM audit")==1);
                break;
            case "guarded-noop":
                Observed(a,b,kind,"UPDATE task SET state='pending' WHERE id=1 AND state<>'pending'",
                    (0,0,0,"pending",0,"pending",0));
                break;
            case "cas":
                Observed(a,b,kind,Cas,(1,1,2,"running",1,"running",1));
                break;
            case "rollback":
                using (var tx=a.BeginTransaction())
                {
                    Observed(a,b,"before-rollback",Cas,(1,1,2,"running",1,"pending",0),tx);
                }
                break;
            case "view":
                Observed(a,b,kind,"UPDATE task_view SET state='running' WHERE id=1",
                    (0,0,2,"running",1,"running",1));
                break;
            default:
                Require(Exec(a,Cas)==1);
                Observed(a,b,kind,Cas,(0,0,0,"running",1,"running",1));
                break;
        }
    }
    finally { dir.Delete(recursive:true); }
}
static SqliteConnection Open(string path)
{
    var c=new SqliteConnection(new SqliteConnectionStringBuilder { DataSource=path, Pooling=false }.ConnectionString);
    c.Open();
    return c;
}
static object Scalar(SqliteConnection c,string sql,SqliteTransaction? tx=null)
{
    using var q=c.CreateCommand();
    q.CommandText=sql;q.Transaction=tx;
    return q.ExecuteScalar()!;
}
static int Exec(SqliteConnection c,string sql,SqliteTransaction? tx=null)
{
    using var q=c.CreateCommand();
    q.CommandText=sql;q.Transaction=tx;
    return q.ExecuteNonQuery();
}
static (string state,long audit) Snapshot(SqliteConnection c,SqliteTransaction? tx=null)
    =>((string)Scalar(c,"SELECT state FROM task WHERE id=1",tx),
       (long)Scalar(c,"SELECT count(*) FROM audit",tx));
static void Require(bool ok) { if (!ok) throw new InvalidOperationException("Unexpected SQLite observation."); }
static void Observed(SqliteConnection a,SqliteConnection b,string label,string sql,
    (int,long,long,string,long,string,long) expected,SqliteTransaction? tx=null)
{
    var baseline=(long)Scalar(a,"SELECT total_changes()",tx);
    var count=Exec(a,sql,tx);
    var changes=(long)Scalar(a,"SELECT changes()",tx);
    var delta=(long)Scalar(a,"SELECT total_changes()",tx)-baseline;
    var own=Snapshot(a,tx);var other=Snapshot(b);
    var result=(count,changes,delta,own.state,own.audit,other.state,other.audit);
    if(result!=expected) throw new InvalidOperationException($"{label}: got {result}, expected {expected}");
    Console.WriteLine($"{label} affected={count} changes={changes} total-delta={delta} A={own.state}/{own.audit} B={other.state}/{other.audit}");
    if(tx is not null)
    {
        tx.Rollback();
        var after=((long)Scalar(a,"SELECT changes()"),(long)Scalar(a,"SELECT total_changes()")-baseline,Snapshot(a),Snapshot(b));
        Require(after==(1L,2L,("pending",0L),("pending",0L)));
        Console.WriteLine("rollback changes=1 total-delta=2 A=pending/0 B=pending/0");
    }
}
