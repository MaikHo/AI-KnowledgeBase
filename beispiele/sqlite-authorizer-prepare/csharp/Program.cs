using Microsoft.Data.Sqlite;
using SQLitePCL;

const string query = "SELECT id FROM t";
const string fresh = "SELECT id FROM t /* fresh */";
Run(true);
Run(false);

void Run(bool reuse)
{
    using var db = new SqliteConnection("Data Source=:memory:;Pooling=False");
    db.Open();
    using (var seed = db.CreateCommand())
    {
        seed.CommandText = "CREATE TABLE t(id INTEGER); INSERT INTO t VALUES(41)";
        seed.ExecuteNonQuery();
        seed.CommandText = "SELECT sqlite_version()";
        Console.Error.WriteLine($"SQLite {seed.ExecuteScalar()}");
    }
    bool allowed = true;
    int reads = 0;
    strdelegate_authorizer authorize = (_, action, table, column, _, _) =>
    {
        if (action == raw.SQLITE_READ && table == "t" && column == "id")
        {
            reads++;
            return allowed ? raw.SQLITE_OK : raw.SQLITE_DENY;
        }
        return raw.SQLITE_OK;
    };
    void Register()
    {
        Require(raw.sqlite3_set_authorizer(db.Handle!, authorize, null!) == raw.SQLITE_OK);
    }
    string Execute(SqliteCommand cmd)
    {
        int before = reads;
        try
        {
            using var reader = cmd.ExecuteReader();
            Require(reader.Read() && reader.GetInt64(0) == 41 && !reader.Read());
            return $"row=41 reads={reads-before}";
        }
        catch (SqliteException ex)
        {
            Require(ex.SqliteErrorCode == raw.SQLITE_AUTH);
            return $"error=23 reads={reads-before}";
        }
    }

    Register();
    using var first = db.CreateCommand();
    first.CommandText = query;
    var initial = Execute(first);
    Require(initial == "row=41 reads=1");
    allowed = false;
    using var newSame = db.CreateCommand();
    newSame.CommandText = query;
    var same = Execute(reuse ? first : newSame);
    using var newFresh = db.CreateCommand();
    newFresh.CommandText = fresh;
    var another = Execute(newFresh);
    Require(same == (reuse ? "row=41 reads=0" : "error=23 reads=1"));
    Require(another == "error=23 reads=1");
    if (reuse)
    {
        Console.WriteLine($"initial: {initial}");
        Console.WriteLine($"policy-changed reused: {same}");
        Console.WriteLine($"policy-changed fresh: {another}");
        Register();
        var reset = Execute(first);
        Require(reset == "error=23 reads=1");
        Console.WriteLine($"authorizer-reinstalled: {reset}");
    }
    else
    {
        Console.WriteLine($"no-reuse: {same}");
    }
    GC.KeepAlive(authorize);
}
static void Require(bool expected) { if (!expected) throw new InvalidOperationException("Unexpected observation."); }
