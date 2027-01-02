using Microsoft.Data.Sqlite;
using SQLitePCL;

var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    foreach (var label in new[] {"read-write","query-only","open-read-only"})
    {
        var path = Path.Combine(folder,label+".db");
        using (var seed = Open(path,SqliteOpenMode.ReadWriteCreate))
        {
            Execute(seed,"CREATE TABLE t(id INTEGER); INSERT INTO t VALUES(1),(2)");
        }
        using (var db = Open(path,label=="open-read-only" ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWrite))
        {
            if(label=="query-only")
            {
                Execute(db,"PRAGMA query_only=ON");
                using var cmd = db.CreateCommand(); cmd.CommandText="PRAGMA query_only";
                Require(Convert.ToInt64(cmd.ExecuteScalar())==1);
            }
            Require(raw.sqlite3_db_readonly(db.Handle!,"main")== (label=="open-read-only" ? 1:0));
            using (var versionCommand = db.CreateCommand()) {versionCommand.CommandText="SELECT sqlite_version()"; Console.Error.WriteLine(versionCommand.ExecuteScalar());}
            var calls = new List<long>();
            db.CreateFunction<long,long>("mark",value=>{calls.Add(value); return value;});
            Require(Rows(db,"SELECT id FROM t ORDER BY id")=="1,2");
            var rc = raw.sqlite3_prepare_v2(db.Handle!,"SELECT mark(id) FROM t ORDER BY id",out var statement);
            Require(rc==0);
            using (statement)
            {
                Require(raw.sqlite3_stmt_readonly(statement)==1);
                Require(calls.Count==0);
            }
            Require(Rows(db,"SELECT mark(id) FROM t ORDER BY id")=="1,2");
            Require(calls.SequenceEqual(new long[]{1,2}));
            int error=0;
            try { Execute(db,"UPDATE t SET id=3 WHERE id=2"); }
            catch(SqliteException ex) {error=ex.SqliteErrorCode;}
            Require(error==(label=="read-write"?0:8));
            var after=Rows(db,"SELECT id FROM t ORDER BY id");
            Require(after==(error==0?"1,3":"1,2"));
            Console.WriteLine($"{label}: rows=1,2 callback=2 update={error} after={after}");
        }
        using var check = Open(path,SqliteOpenMode.ReadOnly);
        Require(Rows(check,"SELECT id FROM t ORDER BY id")==(label=="read-write"?"1,3":"1,2"));
    }
    Console.WriteLine("reopen: verified all three");
}
finally { Directory.Delete(folder,true); }

static SqliteConnection Open(string path,SqliteOpenMode mode)
{
    var connection=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,Mode=mode,Pooling=false}.ToString());
    connection.Open(); return connection;
}
static void Execute(SqliteConnection db,string sql)
{
    using var cmd=db.CreateCommand(); cmd.CommandText=sql; cmd.ExecuteNonQuery();
}
static string Rows(SqliteConnection db,string sql)
{
    using var cmd=db.CreateCommand(); cmd.CommandText=sql;
    using var reader=cmd.ExecuteReader(); var values=new List<long>();
    while(reader.Read()) values.Add(reader.GetInt64(0));
    return string.Join(",",values);
}
static void Require(bool value) {if(!value) throw new InvalidOperationException("Unexpected observation.");}
