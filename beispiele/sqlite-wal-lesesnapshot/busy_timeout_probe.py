"""Synthetic SQLite native lock-wait comparison; no external dependencies."""
from contextlib import closing
from pathlib import Path
from tempfile import TemporaryDirectory
from time import monotonic
import sqlite3

with TemporaryDirectory(prefix="kb-busy-") as folder:
    path = Path(folder) / "probe.sqlite"
    with closing(sqlite3.connect(path, isolation_level=None)) as holder, closing(
        sqlite3.connect(path, isolation_level=None, timeout=1)
    ) as contender:
        assert holder.execute("PRAGMA journal_mode=WAL").fetchone()[0] == "wal"
        holder.execute("CREATE TABLE item(value INTEGER NOT NULL)")
        holder.execute("INSERT INTO item VALUES(1)")
        print(f"sqlite={sqlite3.sqlite_version}")
        holder.execute("BEGIN IMMEDIATE")
        for busy_ms in (0, 1800):
            contender.execute(f"PRAGMA busy_timeout={busy_ms}")
            assert contender.execute("PRAGMA busy_timeout").fetchone()[0] == busy_ms
            start = monotonic()
            try:
                contender.execute("UPDATE item SET value=2")
            except sqlite3.OperationalError as error:
                assert error.sqlite_errorcode == sqlite3.SQLITE_BUSY
                print(f"busy_ms={busy_ms} sqlite_code={error.sqlite_errorcode} elapsed_ms={(monotonic()-start)*1000:.0f}")
            else:
                raise AssertionError("Competing write must not succeed while the lock is held.")
        assert contender.execute("SELECT value FROM item").fetchone()[0] == 1
        holder.execute("ROLLBACK")
        contender.execute("UPDATE item SET value=3")
        assert holder.execute("SELECT value FROM item").fetchone()[0] == 3
        print("unchanged_while_locked=true write_after_release=true")
