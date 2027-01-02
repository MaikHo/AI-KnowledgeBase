"""Controlled temporary SQLite database; the function only counts calls in memory."""
import sqlite3
import tempfile
from pathlib import Path
from contextlib import closing

def observe(conn, label, expected_update):
    calls = []
    def mark(value):
        calls.append(value)
        return value
    conn.create_function("mark", 1, mark)
    rows = conn.execute("SELECT id FROM t ORDER BY id").fetchall()
    assert rows == [(1,), (2,)]
    assert conn.execute("SELECT mark(id) FROM t ORDER BY id").fetchall() == rows
    assert calls == [1, 2]
    code = 0
    try:
        conn.execute("UPDATE t SET id=3 WHERE id=2")
    except sqlite3.Error as ex:
        code = ex.sqlite_errorcode
    assert code == expected_update
    result = [r[0] for r in conn.execute("SELECT id FROM t ORDER BY id")]
    assert result == ([1, 3] if code == 0 else [1, 2])
    print(f"{label}: rows=1,2 callback=2 update={code} after={','.join(map(str, result))}")

with tempfile.TemporaryDirectory() as work:
    for label in ("read-write", "query-only", "open-read-only"):
        path = Path(work) / (label + ".db")
        with closing(sqlite3.connect(path, isolation_level=None)) as seed:
            seed.executescript("CREATE TABLE t(id INTEGER); INSERT INTO t VALUES(1),(2)")
        uri = path.as_uri() + ("?mode=ro" if label == "open-read-only" else "?mode=rw")
        with closing(sqlite3.connect(uri, uri=True, isolation_level=None)) as db:
            if label == "query-only":
                db.execute("PRAGMA query_only=ON")
                assert db.execute("PRAGMA query_only").fetchone() == (1,)
            observe(db, label, 0 if label == "read-write" else sqlite3.SQLITE_READONLY)
        with closing(sqlite3.connect(path)) as check:
            assert check.execute("SELECT id FROM t ORDER BY id").fetchall() == ([(1,), (3,)] if label == "read-write" else [(1,), (2,)])
print("reopen: verified all three")
