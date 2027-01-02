"""Observe savepoint boundaries in separate synthetic SQLite databases."""
from contextlib import closing
from pathlib import Path
import sqlite3
import tempfile
import sys

def execute(c, sql):
    with closing(c.execute(sql)):
        pass

def count(c, table):
    with closing(c.execute(f"SELECT count(*) FROM {table}")) as r:
        return r.fetchone()[0]

def observe(a, b, label, expected, table="ledger"):
    result = (count(a, table), count(b, table), int(a.in_transaction))
    assert result == expected, (label, result, expected)
    print(f"{label} A={result[0]} B={result[1]} active={result[2]}")

print(f"SQLite {sqlite3.sqlite_version}", file=sys.stderr)
for kind in ("inner", "root", "rewind", "deferred"):
    with tempfile.TemporaryDirectory() as d:
        path = str(Path(d) / "probe.db")
        with closing(sqlite3.connect(path, isolation_level=None)) as a, closing(sqlite3.connect(path, isolation_level=None)) as b:
            execute(a, "CREATE TABLE ledger(id INTEGER PRIMARY KEY)")
            execute(a, "PRAGMA foreign_keys=ON")
            execute(a, "CREATE TABLE child(id INTEGER PRIMARY KEY REFERENCES ledger(id) DEFERRABLE INITIALLY DEFERRED)")
            if kind == "inner":
                execute(a, "BEGIN")
                execute(a, "SAVEPOINT step")
                execute(a, "INSERT INTO ledger VALUES(1)")
                execute(a, "RELEASE step")
                observe(a, b, "inner release", (1, 0, 1))
                execute(a, "ROLLBACK")
                observe(a, b, "outer rollback", (0, 0, 0))
            elif kind == "root":
                execute(a, "SAVEPOINT root")
                execute(a, "INSERT INTO ledger VALUES(1)")
                execute(a, "RELEASE root")
                observe(a, b, "root release", (1, 1, 0))
            elif kind == "rewind":
                execute(a, "SAVEPOINT root")
                execute(a, "INSERT INTO ledger VALUES(1)")
                execute(a, "SAVEPOINT step")
                execute(a, "INSERT INTO ledger VALUES(2)")
                execute(a, "ROLLBACK TO step")
                observe(a, b, "rewind once", (1, 0, 1))
                execute(a, "INSERT INTO ledger VALUES(3)")
                execute(a, "ROLLBACK TO step")
                observe(a, b, "rewind again", (1, 0, 1))
                execute(a, "RELEASE step")
                execute(a, "RELEASE root")
                observe(a, b, "root after rewind", (1, 1, 0))
            else:
                execute(a, "SAVEPOINT root")
                execute(a, "SAVEPOINT step")
                execute(a, "INSERT INTO child VALUES(1)")
                execute(a, "RELEASE step")
                observe(a, b, "deferred inner", (1, 0, 1), "child")
                try:
                    execute(a, "RELEASE root")
                    raise AssertionError("deferred foreign key should fail")
                except sqlite3.IntegrityError as e:
                    assert e.sqlite_errorcode == 787
                    print("deferred root error=787")
                observe(a, b, "after failed release", (1, 0, 1), "child")
                execute(a, "INSERT INTO ledger VALUES(1)")
                execute(a, "RELEASE root")
                observe(a, b, "repaired root", (1, 1, 0), "child")
