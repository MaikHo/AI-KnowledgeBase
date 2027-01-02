"""SQLite conflict modes: statement failure and durable effects are separate."""
from contextlib import closing
from pathlib import Path
import sqlite3
import tempfile
import sys

def execute(c, sql):
    with closing(c.execute(sql)):
        pass

def ids(c):
    with closing(c.execute("SELECT id FROM ledger ORDER BY id")) as r:
        return ",".join(str(row[0]) for row in r)

def observe(a, b, label, expected):
    result = (ids(a), ids(b), int(a.in_transaction))
    assert result == expected, (label, result, expected)
    print(f"{label} A={result[0]} B={result[1]} active={result[2]}")

# Every tuple gives the exact expectations before/after the host decision.
profiles = [
    ("abort", "ABORT", "COMMIT", 2067, ("1,9", "1", 1), ("1,9", "1,9", 0)),
    ("fail-commit", "FAIL", "COMMIT", 2067, ("1,2,9", "1", 1), ("1,2,9", "1,2,9", 0)),
    ("fail-rollback", "FAIL", "ROLLBACK", 2067, ("1,2,9", "1", 1), ("1", "1", 0)),
    ("rollback", "ROLLBACK", None, 2067, ("1", "1", 0), ("1", "1", 0)),
    ("ignore", "IGNORE", "COMMIT", 0, ("1,2,4,9", "1", 1), ("1,2,4,9", "1,2,4,9", 0)),
    ("replace", "REPLACE", "COMMIT", 0, ("2,3,4,9", "1", 1), ("2,3,4,9", "2,3,4,9", 0)),
    ("autocommit-fail", "FAIL", None, 2067, ("1,2", "1,2", 0), ("1,2", "1,2", 0)),
]

print(f"SQLite {sqlite3.sqlite_version}", file=sys.stderr)
for label, mode, action, error, before, after in profiles:
    with tempfile.TemporaryDirectory() as d:
        path = str(Path(d) / "probe.db")
        with closing(sqlite3.connect(path, isolation_level=None)) as a, closing(sqlite3.connect(path, isolation_level=None)) as b:
            execute(a, "CREATE TABLE ledger(id INTEGER PRIMARY KEY, key TEXT UNIQUE)")
            execute(a, "INSERT INTO ledger VALUES(1,'existing')")
            if label != "autocommit-fail":
                execute(a, "BEGIN")
                execute(a, "INSERT INTO ledger VALUES(9,'earlier')")
            code = 0
            try:
                # mode is from the fixed local profile table, not user SQL.
                execute(a, f"INSERT OR {mode} INTO ledger VALUES (2,'new'),(3,'existing'),(4,'later')")
            except sqlite3.IntegrityError as e:
                code = e.sqlite_errorcode
            assert code == error, (label, code, error)
            print(f"{label} result={code}")
            observe(a, b, label + " before", before)
            if action:
                execute(a, action)
            observe(a, b, label + " after", after)
