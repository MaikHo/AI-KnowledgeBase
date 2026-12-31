"""Only self-created temporary SQLite databases; no production access."""
from contextlib import closing
from pathlib import Path
from tempfile import TemporaryDirectory
import sqlite3

def run(mode, wal=True):
    with TemporaryDirectory(prefix="wal-noop-") as folder:
        path = Path(folder) / "probe.db"
        with closing(sqlite3.connect(path, isolation_level=None)) as db:
            assert db.execute("PRAGMA journal_mode=" + ("WAL" if wal else "DELETE")).fetchone()[0] == ("wal" if wal else "delete")
            db.execute("PRAGMA wal_autocheckpoint=0")
            db.execute("CREATE TABLE marker(value INTEGER)")
            db.execute("INSERT INTO marker VALUES (1)")
            if wal:
                assert db.execute("PRAGMA main.wal_checkpoint(TRUNCATE)").fetchone() == (0, 0, 0)
            before = path.read_bytes()
            db.execute("UPDATE marker SET value=2")
            assert db.execute("SELECT value FROM marker").fetchone() == (2,)
            if wal:
                assert path.read_bytes() == before
            # The selected mode is from the fixed test list below, not external input.
            committed = path.read_bytes()
            sql = "PRAGMA main.wal_checkpoint" + ("(" + mode + ")" if mode else "")
            status, frames, copied = db.execute(sql).fetchone()
            changed = path.read_bytes() != committed
            if not wal:
                assert (status, frames, copied, changed) == (0, -1, -1, False)
            elif mode.lower() == "noop":
                assert status == 0 and frames > 0 and copied == 0 and not changed
            else:
                assert status == 0 and frames > 0 and copied == frames and changed
            assert db.execute("SELECT value FROM marker").fetchone() == (2,)
            print(f"{mode or 'omitted'} {'WAL' if wal else 'DELETE'}: {status},{frames},{copied}; main_changed={int(changed)}")

print("SQLite " + sqlite3.sqlite_version)
for mode in ("NOOP", "noop", "NOOPP", "PASSIVE", ""):
    run(mode)
run("NOOP", False)
