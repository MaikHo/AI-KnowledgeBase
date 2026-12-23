"""Synthetic WAL backup checks. Only self-created temporary databases."""
from contextlib import closing
from pathlib import Path
import shutil
import sqlite3
import tempfile
import unittest


def value(connection):
    return connection.execute("SELECT value FROM marker").fetchone()[0]


class WalBackupTests(unittest.TestCase):
    def test_main_file_copy_is_valid_but_missing_committed_wal_change(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            source, raw_copy, online = (root / name for name in
                                        ("source.sqlite", "raw.sqlite", "online.sqlite"))
            with closing(sqlite3.connect(source)) as writer:
                self.assertEqual(writer.execute("PRAGMA journal_mode=WAL").fetchone()[0], "wal")
                writer.execute("PRAGMA wal_autocheckpoint=0")
                writer.execute("CREATE TABLE marker(value INTEGER NOT NULL)")
                writer.execute("INSERT INTO marker VALUES (1)")
                writer.commit()
                self.assertEqual(writer.execute("PRAGMA wal_checkpoint(TRUNCATE)").fetchone(), (0, 0, 0))

                writer.execute("UPDATE marker SET value=2")
                writer.commit()
                self.assertEqual(value(writer), 2)
                self.assertGreater(source.with_name(source.name + "-wal").stat().st_size, 0)

                # Deliberately wrong backup method on a quiescent synthetic source:
                # copy only the main file, without the still-open WAL.
                shutil.copyfile(source, raw_copy)
                with closing(sqlite3.connect(raw_copy)) as copied:
                    self.assertEqual(copied.execute("PRAGMA integrity_check").fetchone()[0], "ok")
                    self.assertEqual(value(copied), 1)

                with closing(sqlite3.connect(online)) as destination:
                    writer.backup(destination)
                with closing(sqlite3.connect(online)) as reopened:
                    self.assertEqual(reopened.execute("PRAGMA integrity_check").fetchone()[0], "ok")
                    self.assertEqual(value(reopened), 2)
                self.assertEqual(value(writer), 2)

    def test_backup_api_replaces_existing_valid_destination_contents(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            with closing(sqlite3.connect(root / "source.sqlite")) as source, closing(
                sqlite3.connect(root / "existing.sqlite")
            ) as destination:
                source.execute("CREATE TABLE marker(value INTEGER NOT NULL)")
                source.execute("INSERT INTO marker VALUES (2)")
                source.commit()
                destination.execute("CREATE TABLE preserved(value INTEGER NOT NULL)")
                destination.execute("INSERT INTO preserved VALUES (99)")
                destination.commit()

                # Only this disposable destination is intentionally overwritten.
                source.backup(destination)
                self.assertEqual(value(destination), 2)
                self.assertIsNone(destination.execute(
                    "SELECT name FROM sqlite_master WHERE name='preserved'"
                ).fetchone())

    def test_checkpointed_main_copy_in_this_quiescent_fixture_has_new_value(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            source, raw_copy = root / "source.sqlite", root / "raw.sqlite"
            with closing(sqlite3.connect(source)) as writer:
                self.assertEqual(writer.execute("PRAGMA journal_mode=WAL").fetchone()[0], "wal")
                writer.execute("PRAGMA wal_autocheckpoint=0")
                writer.execute("CREATE TABLE marker(value INTEGER NOT NULL)")
                writer.execute("INSERT INTO marker VALUES (2)")
                writer.commit()
                self.assertEqual(writer.execute("PRAGMA wal_checkpoint(TRUNCATE)").fetchone(), (0, 0, 0))
                # Quiescent fixture, no new writes after checkpoint. Not a live copying protocol.
                shutil.copyfile(source, raw_copy)
                with closing(sqlite3.connect(raw_copy)) as copied:
                    self.assertEqual(copied.execute("PRAGMA integrity_check").fetchone()[0], "ok")
                    self.assertEqual(value(copied), 2)


if __name__ == "__main__":
    print("SQLite", sqlite3.sqlite_version)
    unittest.main(verbosity=2)
