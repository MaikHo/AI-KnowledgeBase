"""SQLite authorizer invocation is not a per-execution authorization decision."""
import sqlite3

QUERY = "SELECT id FROM t"
FRESH = "SELECT id FROM t /* fresh */"

def run(cache: int) -> None:
    db = sqlite3.connect(":memory:", cached_statements=cache)
    db.execute("CREATE TABLE t(id INTEGER)")
    db.execute("INSERT INTO t VALUES(41)")
    db.commit()
    allowed = True
    reads = 0

    def authorize(action, table, column, _database, _trigger):
        nonlocal reads
        if action == sqlite3.SQLITE_READ and table == "t" and column == "id":
            reads += 1
            return sqlite3.SQLITE_OK if allowed else sqlite3.SQLITE_DENY
        return sqlite3.SQLITE_OK

    def execute(sql):
        nonlocal reads
        before = reads
        try:
            rows = db.execute(sql).fetchall()
            assert rows == [(41,)]
            return f"row=41 reads={reads-before}"
        except sqlite3.DatabaseError as exc:
            assert exc.sqlite_errorcode == sqlite3.SQLITE_AUTH
            return f"error=23 reads={reads-before}"

    try:
        db.set_authorizer(authorize)
        first = execute(QUERY)
        assert first == "row=41 reads=1"
        allowed = False
        same = execute(QUERY)
        fresh = execute(FRESH)
        assert same == ("row=41 reads=0" if cache else "error=23 reads=1")
        assert fresh == "error=23 reads=1"
        if cache:
            print("initial:", first)
            print("policy-changed reused:", same)
            print("policy-changed fresh:", fresh)
            db.set_authorizer(authorize)
            reset = execute(QUERY)
            assert reset == "error=23 reads=1"
            print("authorizer-reinstalled:", reset)
        else:
            print("no-reuse:", same)
    finally:
        db.close()

print("SQLite", sqlite3.sqlite_version, file=__import__("sys").stderr)
run(16)
run(0)
