"""Synthetic SQLite grant-generation tests; no real source files or network."""
import sqlite3
import tempfile
import unittest
from contextlib import closing
from pathlib import Path


class GrantGenerationTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.path = Path(self.tmp.name) / 'workspace.sqlite'
        self.index_path = Path(self.tmp.name) / 'index.sqlite'
        with closing(sqlite3.connect(self.path, isolation_level=None)) as db:
            db.executescript('''
                CREATE TABLE grants(id TEXT PRIMARY KEY, root TEXT NOT NULL,
                                    enabled INTEGER NOT NULL, generation INTEGER NOT NULL);
                INSERT INTO grants VALUES('demo', 'synthetic-root', 1, 1);
                CREATE TABLE chunks(id TEXT PRIMARY KEY, generation INTEGER, body TEXT);
                INSERT INTO chunks VALUES('demo', 1, 'old');
            ''')
        with closing(sqlite3.connect(self.index_path, isolation_level=None)) as idx:
            idx.executescript('''CREATE TABLE chunks(id TEXT PRIMARY KEY, generation INTEGER, body TEXT);
                                 INSERT INTO chunks VALUES('demo', 1, 'old');''')

    def regrant(self):
        with closing(sqlite3.connect(self.path, isolation_level=None)) as db:
            db.execute("UPDATE grants SET enabled=0, generation=2 WHERE id='demo'")
            db.execute("UPDATE grants SET enabled=1, generation=3 WHERE id='demo'")
            db.execute("UPDATE chunks SET generation=3, body='new' WHERE id='demo'")
        with closing(sqlite3.connect(self.index_path, isolation_level=None)) as idx:
            idx.execute("UPDATE chunks SET generation=3, body='new' WHERE id='demo'")

    def test_root_only_check_accepts_old_scan_after_regrant(self):
        self.regrant()
        with closing(sqlite3.connect(self.path, isolation_level=None)) as db:
            accepted = db.execute("SELECT 1 FROM grants WHERE id='demo' AND root='synthetic-root' AND enabled=1").fetchone()
            self.assertEqual((1,), accepted)
            db.execute("UPDATE chunks SET generation=1, body='old' WHERE id='demo'")
            self.assertEqual((1, 'old'), db.execute("SELECT generation, body FROM chunks").fetchone())

    def guarded_write(self, generation, body):
        with closing(sqlite3.connect(self.path, isolation_level=None)) as db:
            db.execute('BEGIN IMMEDIATE')
            try:
                count = db.execute('''UPDATE chunks SET generation=?, body=? WHERE id='demo'
                    AND EXISTS (SELECT 1 FROM grants WHERE id='demo' AND root='synthetic-root'
                    AND enabled=1 AND generation=?)''', (generation, body, generation)).rowcount
                db.execute('COMMIT')
            except BaseException:
                if db.in_transaction:
                    db.execute('ROLLBACK')
                raise
            return count, db.execute('SELECT generation, body FROM chunks').fetchone()

    def test_same_database_generation_guard_rejects_old_scan(self):
        self.regrant()
        self.assertEqual((0, (3, 'new')), self.guarded_write(1, 'old'))

    def test_same_database_current_generation_can_publish(self):
        self.regrant()
        self.assertEqual((1, (3, 'fresh')), self.guarded_write(3, 'fresh'))

    def test_cross_file_check_then_write_has_gap(self):
        with closing(sqlite3.connect(self.path, isolation_level=None)) as db:
            allowed = db.execute("SELECT generation FROM grants WHERE id='demo' AND enabled=1").fetchone()
        self.assertEqual((1,), allowed)
        self.regrant()  # deliberately between the policy check and a separate index write
        with closing(sqlite3.connect(self.index_path, isolation_level=None)) as idx:
            idx.execute("UPDATE chunks SET generation=1, body='old' WHERE id='demo'")
            self.assertEqual((1, 'old'), idx.execute('SELECT generation, body FROM chunks').fetchone())
        with closing(sqlite3.connect(self.path, isolation_level=None)) as db:
            current = db.execute("SELECT generation FROM grants WHERE id='demo' AND enabled=1").fetchone()[0]
        with closing(sqlite3.connect(self.index_path, isolation_level=None)) as idx:
            # Filtering the stale row avoids returning it in this ordered probe,
            # but the current chunk was overwritten: freshness/availability is lost.
            self.assertEqual([], idx.execute('SELECT body FROM chunks WHERE generation=?', (current,)).fetchall())


if __name__ == '__main__':
    unittest.main(verbosity=2)
