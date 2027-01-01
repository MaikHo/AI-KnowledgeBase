"""Synthetic local task/evidence ledger, real SQLite, no production data."""
import sqlite3
import sys
print(f"SQLite {sqlite3.sqlite_version}", file=sys.stderr)
import tempfile
from pathlib import Path
from contextlib import closing

schema = """
CREATE TABLE task(id INTEGER PRIMARY KEY);
CREATE TABLE immediate_note(id INTEGER PRIMARY KEY, task INTEGER NOT NULL REFERENCES task(id));
CREATE TABLE deferred_note(id INTEGER PRIMARY KEY, task INTEGER NOT NULL REFERENCES task(id) DEFERRABLE INITIALLY DEFERRED);
"""
def count(c, table):
    return c.execute(f"SELECT count(*) FROM {table}").fetchone()[0]
def violations(c):
    return len(c.execute("PRAGMA foreign_key_check").fetchall())
def fk(c):
    return c.execute("PRAGMA foreign_keys").fetchone()[0]
def expect_constraint(action):
    try:
        action()
    except sqlite3.IntegrityError as e:
        assert e.sqlite_errorcode == sqlite3.SQLITE_CONSTRAINT_FOREIGNKEY
    else:
        raise AssertionError("Foreign-key constraint did not fail")

for name in ("per-connection", "enable-in-transaction", "immediate", "deferred-repair",
             "deferred-rollback", "deferred-valid"):
    with tempfile.TemporaryDirectory() as tmp:
        path = str(Path(tmp) / "ledger.db")
        with closing(sqlite3.connect(path, isolation_level=None)) as a, closing(sqlite3.connect(path, isolation_level=None)) as b:
            a.execute("PRAGMA foreign_keys=ON")
            b.execute("PRAGMA foreign_keys=OFF")
            a.executescript(schema)
            assert fk(a) == 1 and fk(b) == 0
            if name == "per-connection":
                expect_constraint(lambda: a.execute("INSERT INTO immediate_note VALUES(1,99)"))
                b.execute("INSERT INTO immediate_note VALUES(1,99)")
                b.execute("PRAGMA foreign_keys=ON")
                assert fk(b) == 1 and count(a,"immediate_note") == 1 and violations(a) == 1
                print("per-connection A=on B=off orphan=1 after-enable=1 check=1")
            elif name == "enable-in-transaction":
                b.execute("BEGIN")
                b.execute("PRAGMA foreign_keys=ON")
                assert fk(b) == 0
                b.execute("INSERT INTO immediate_note VALUES(1,99)")
                b.execute("COMMIT")
                assert count(a,"immediate_note") == 1 and violations(a) == 1
                print("enable-in-transaction inside=off committed-orphan=1 check=1")
            elif name == "immediate":
                a.execute("BEGIN")
                expect_constraint(lambda: a.execute("INSERT INTO immediate_note VALUES(1,99) RETURNING id").fetchall())
                a.execute("ROLLBACK")
                assert count(b,"immediate_note") == 0
                print("immediate RETURNING=constraint outside=0")
            else:
                a.execute("BEGIN")
                ids = a.execute("INSERT INTO deferred_note VALUES(1,99) RETURNING id").fetchall()
                assert ids == [(1,)] and count(b,"deferred_note") == 0
                if name == "deferred-valid":
                    a.execute("INSERT INTO task VALUES(99)")
                    a.execute("COMMIT")
                    assert count(b,"deferred_note") == 1 and violations(b) == 0
                    print("deferred-valid returned=1 outside-before=0 commit=ok outside-after=1")
                    continue
                expect_constraint(lambda: a.execute("COMMIT"))
                assert a.in_transaction and count(a,"deferred_note") == 1 and count(b,"deferred_note") == 0
                if name == "deferred-repair":
                    a.execute("INSERT INTO task VALUES(99)")
                    a.execute("COMMIT")
                    assert count(b,"deferred_note") == 1 and violations(b) == 0
                    print("deferred-repair returned=1 failed-commit=constraint outside=0 repaired-commit=ok outside-after=1")
                else:
                    a.execute("ROLLBACK")
                    assert count(b,"deferred_note") == 0 and violations(b) == 0
                    print("deferred-rollback returned=1 failed-commit=constraint outside=0 rollback=ok outside-after=0")
