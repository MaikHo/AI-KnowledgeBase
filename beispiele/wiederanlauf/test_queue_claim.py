"""Kleine SQLite-WAL-Queue: Schreibsperre, Sichtbarkeit und Commit-Grenze."""
from contextlib import closing
from pathlib import Path
import sqlite3
import tempfile
import unittest


def claim_next(db, owner):
    # Der Aufrufer darf das Ergebnis erst nach erfolgreichem Commit verwenden.
    rows = db.execute(
        """UPDATE jobs SET owner = ?
           WHERE id = (SELECT id FROM jobs WHERE owner IS NULL ORDER BY id LIMIT 1)
           RETURNING id""",
        (owner,),
    ).fetchall()
    return rows[0] if rows else None


class QueueClaimTests(unittest.TestCase):
    def setUp(self):
        folder = self.enterContext(tempfile.TemporaryDirectory())
        path = Path(folder) / "queue.sqlite"
        self.a, self.b = [
            self.enterContext(closing(sqlite3.connect(path, isolation_level=None, timeout=0)))
            for _ in range(2)
        ]
        self.assertEqual(self.a.execute("PRAGMA journal_mode=WAL").fetchone(), ("wal",))
        self.a.executescript(
            "CREATE TABLE jobs(id INTEGER PRIMARY KEY, owner TEXT);"
            "INSERT INTO jobs(id) VALUES (1), (2);"
        )

    def rows(self):
        return self.b.execute("SELECT id, owner FROM jobs ORDER BY id").fetchall()

    def test_returning_is_not_a_commit(self):
        self.a.execute("BEGIN IMMEDIATE")
        self.assertEqual(claim_next(self.a, "A"), (1,))
        self.assertEqual(self.rows(), [(1, None), (2, None)])
        self.a.execute("ROLLBACK")
        self.assertEqual(claim_next(self.b, "B"), (1,))
        self.assertEqual(self.rows(), [(1, "B"), (2, None)])

    def test_open_writer_blocks_another_claim_even_with_pending_second_job(self):
        self.a.execute("BEGIN IMMEDIATE")
        self.assertEqual(claim_next(self.a, "A"), (1,))
        with self.assertRaises(sqlite3.OperationalError) as failure:
            claim_next(self.b, "B")
        self.assertEqual(failure.exception.sqlite_errorcode, sqlite3.SQLITE_BUSY)
        self.assertEqual(self.rows(), [(1, None), (2, None)])
        self.a.execute("COMMIT")
        self.assertEqual(claim_next(self.b, "B"), (2,))
        self.assertIsNone(claim_next(self.b, "B"))
        self.assertEqual(self.rows(), [(1, "A"), (2, "B")])

    def test_dispatch_after_commit_does_not_hold_writer_lock(self):
        # A gilt nach Commit als noch arbeitend; es gibt bewusst keinen Abschluss.
        self.a.execute("BEGIN IMMEDIATE")
        self.assertEqual(claim_next(self.a, "A"), (1,))
        self.a.execute("COMMIT")
        self.assertEqual(claim_next(self.b, "B"), (2,))
        self.assertEqual(self.rows(), [(1, "A"), (2, "B")])

    def test_select_then_unchecked_update_is_not_a_claim(self):
        read = "SELECT id FROM jobs WHERE owner IS NULL ORDER BY id LIMIT 1"
        a = self.a.execute(read).fetchone()[0]
        b = self.b.execute(read).fetchone()[0]
        self.assertEqual((a, b), (1, 1))
        unsafe = "UPDATE jobs SET owner=? WHERE id=?"
        self.assertEqual(self.a.execute(unsafe, ("A", a)).rowcount, 1)
        self.assertEqual(self.b.execute(unsafe, ("B", b)).rowcount, 1)
        self.assertEqual(self.rows(), [(1, "B"), (2, None)])


if __name__ == "__main__":
    unittest.main()
