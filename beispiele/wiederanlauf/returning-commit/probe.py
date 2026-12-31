"""One writer, one read-only witness; no external effects."""
import sqlite3
import tempfile
from pathlib import Path

def check(condition):
    if not condition:
        raise AssertionError("contract violated")

def run(mode):
    with tempfile.TemporaryDirectory() as directory:
        path = Path(directory) / "queue.db"
        a = sqlite3.connect(path, isolation_level=None, timeout=0)
        b = sqlite3.connect(path, isolation_level=None, timeout=0)
        try:
            a.execute("PRAGMA journal_mode=WAL").fetchall()
            a.execute("CREATE TABLE task(id INTEGER PRIMARY KEY, owner TEXT)")
            a.execute("INSERT INTO task VALUES(1,NULL),(2,NULL)")
            def visible():
                return b.execute("SELECT COUNT(*) FROM task WHERE owner='A'").fetchone()[0]
            a.execute("BEGIN IMMEDIATE")
            if mode == "select":
                a.execute("UPDATE task SET owner='A'")
                cursor = a.execute("SELECT id FROM task ORDER BY id")
                check(cursor.fetchone() == (1,) and visible() == 0)
                a.execute("COMMIT")
                check(visible() == 2 and cursor.fetchone() == (2,))
                cursor.close()
                return "select: commit=ok, witness=2, remaining=1"
            cursor = a.execute("UPDATE task SET owner='A' RETURNING id")
            first = cursor.fetchone()[0]
            check(first in (1, 2) and visible() == 0)
            if mode == "drain":
                try:
                    a.execute("COMMIT")
                except sqlite3.OperationalError as error:
                    check(error.sqlite_errorcode == sqlite3.SQLITE_BUSY)
                else:
                    raise AssertionError("commit unexpectedly succeeded with active write")
                check(visible() == 0 and a.in_transaction)
                remaining = cursor.fetchall()
                check(len(remaining) == 1 and {first, remaining[0][0]} == {1, 2})
                cursor.close()
                a.execute("COMMIT")
                check(visible() == 2)
                return "drain: read=1, commit=BUSY, witness=0, remaining=1, retry=ok, witness=2"
            if mode == "last-row":
                second = cursor.fetchone()[0]
                check({first, second} == {1, 2} and visible() == 0)
                a.execute("COMMIT")
                check(visible() == 2 and cursor.fetchone() is None)
                cursor.close()
                return "last-row: read=2, commit=ok, witness=2"
            cursor.close()
            if mode == "close":
                a.execute("COMMIT")
                check(visible() == 2)
                return "close: read=1, close, commit=ok, witness=2"
            a.execute("ROLLBACK")
            check(visible() == 0)
            return "rollback: read=1, close, rollback=ok, witness=0"
        finally:
            a.close()
            b.close()

if __name__ == "__main__":
    print(f"SQLite {sqlite3.sqlite_version}")
    for profile in ("drain", "last-row", "close", "select", "rollback"):
        print(run(profile))
