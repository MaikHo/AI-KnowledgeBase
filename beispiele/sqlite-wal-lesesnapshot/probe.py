from pathlib import Path
from sqlite3 import connect, sqlite_version
from tempfile import TemporaryDirectory

with TemporaryDirectory() as root:
    path = Path(root) / "probe.db"
    with connect(path, isolation_level=None) as writer, connect(path, isolation_level=None) as reader:
        def checkpoint(mode):
            return writer.execute("PRAGMA wal_checkpoint(" + mode + ")").fetchone()

        assert writer.execute("PRAGMA journal_mode=WAL").fetchone() == ("wal",)
        writer.execute("PRAGMA wal_autocheckpoint=0")
        writer.execute("PRAGMA busy_timeout=0")
        writer.execute("CREATE TABLE item(value INTEGER NOT NULL)")
        writer.execute("INSERT INTO item VALUES(1)")
        assert checkpoint("TRUNCATE") == (0, 0, 0)
        reader.execute("BEGIN")
        assert reader.execute("SELECT value FROM item").fetchone() == (1,)
        writer.execute("UPDATE item SET value=2")
        assert writer.execute("SELECT value FROM item").fetchone() == (2,)
        assert reader.execute("SELECT value FROM item").fetchone() == (1,)
        busy, log, done = checkpoint("PASSIVE")
        assert busy == 0 and log > done >= 0
        print("snapshot=pinned active_writer_commit=visible passive_partial=true")
        assert checkpoint("TRUNCATE")[0] == 1
        print("truncate_with_reader=busy")
        reader.execute("COMMIT")
        assert checkpoint("TRUNCATE") == (0, 0, 0)
        assert reader.execute("SELECT value FROM item").fetchone() == (2,)
        print("truncate_after_reader=complete new_value=2")
        print("sqlite=" + sqlite_version)
