"""Reproduce FTS5 external-content consistency across SQLite write paths.

Only fresh synthetic databases are used. Python 3.12+, SQLite with FTS5.
"""
from contextlib import closing
from pathlib import Path
import sqlite3
import tempfile
import unittest

SCHEMA = """
CREATE TABLE document(id INTEGER PRIMARY KEY, body TEXT NOT NULL);
CREATE VIRTUAL TABLE search USING fts5(
    body, content='document', content_rowid='id'
);
CREATE TABLE audit(event TEXT NOT NULL);
CREATE TRIGGER document_insert AFTER INSERT ON document BEGIN
    INSERT INTO search(rowid, body) VALUES(new.id, new.body);
    INSERT INTO audit VALUES('insert');
END;
CREATE TRIGGER document_update AFTER UPDATE ON document BEGIN
    INSERT INTO search(search, rowid, body) VALUES('delete', old.id, old.body);
    INSERT INTO search(rowid, body) VALUES(new.id, new.body);
    INSERT INTO audit VALUES('update');
END;
CREATE TRIGGER document_delete AFTER DELETE ON document BEGIN
    INSERT INTO search(search, rowid, body) VALUES('delete', old.id, old.body);
    INSERT INTO audit VALUES('delete');
END;
INSERT INTO document VALUES(1, 'orchid');
DELETE FROM audit;
"""
UPDATE = "UPDATE document SET body='cedar' WHERE id=1"
UPSERT = """
INSERT INTO document VALUES(1, 'cedar')
ON CONFLICT(id) DO UPDATE SET body=excluded.body
"""
REPLACE = "INSERT OR REPLACE INTO document VALUES(1, 'cedar')"


def connect(path=":memory:", recursive=False):
    conn = sqlite3.connect(path, autocommit=True)
    conn.execute("PRAGMA recursive_triggers=" + ("ON" if recursive else "OFF"))
    assert conn.execute("PRAGMA recursive_triggers").fetchone() == (int(recursive),)
    return conn


def query(conn, token):
    return conn.execute(
        "SELECT rowid, body FROM search WHERE search MATCH ? ORDER BY rowid",
        (token,),
    ).fetchall()


def integrity(conn, rank):
    conn.execute("INSERT INTO search(search, rank) VALUES('integrity-check', ?)", (rank,))


class WriteContract(unittest.TestCase):
    def assert_state(self, conn, body, old, new, events):
        self.assertEqual(conn.execute("SELECT id, body FROM document").fetchall(), body)
        self.assertEqual(conn.execute("SELECT rowid, body FROM search").fetchall(), body)
        self.assertEqual(query(conn, "orchid"), old)
        self.assertEqual(query(conn, "cedar"), new)
        self.assertEqual(conn.execute("SELECT event FROM audit ORDER BY rowid").fetchall(),
                         [(event,) for event in events])

    def assert_clean(self, conn, events):
        self.assert_state(conn, [(1, "cedar")], [], [(1, "cedar")], events)
        integrity(conn, 0)
        integrity(conn, 1)

    def assert_stale(self, conn):
        self.assert_state(conn, [(1, "cedar")], [(1, "cedar")], [(1, "cedar")], ["insert"])
        integrity(conn, 0)
        with self.assertRaises(sqlite3.DatabaseError) as err:
            integrity(conn, 1)
        self.assertEqual(err.exception.sqlite_errorname, "SQLITE_CORRUPT_VTAB")

    def test_update_both_settings(self):
        for recursive in (False, True):
            with self.subTest(recursive=recursive), closing(connect(recursive=recursive)) as conn:
                conn.executescript(SCHEMA)
                conn.execute(UPDATE)
                self.assert_clean(conn, ["update"])

    def test_upsert_both_settings(self):
        for recursive in (False, True):
            with self.subTest(recursive=recursive), closing(connect(recursive=recursive)) as conn:
                conn.executescript(SCHEMA)
                conn.execute(UPSERT)
                self.assert_clean(conn, ["update"])

    def test_replace_off_is_negative_control(self):
        with closing(connect()) as conn:
            conn.executescript(SCHEMA)
            conn.execute(REPLACE)
            self.assert_stale(conn)

    def test_replace_on_fires_delete_before_insert(self):
        with closing(connect(recursive=True)) as conn:
            conn.executescript(SCHEMA)
            conn.execute(REPLACE)
            self.assert_clean(conn, ["delete", "insert"])

    def test_explicit_delete_both_settings(self):
        for recursive in (False, True):
            with self.subTest(recursive=recursive), closing(connect(recursive=recursive)) as conn:
                conn.executescript(SCHEMA)
                conn.execute("DELETE FROM document WHERE id=1")
                self.assert_state(conn, [], [], [], ["delete"])
                integrity(conn, 0)
                integrity(conn, 1)

    def test_rollback_restores_content_and_index(self):
        for sql in (UPDATE, REPLACE):
            with self.subTest(sql=sql), closing(connect()) as conn:
                conn.executescript(SCHEMA)
                conn.execute("BEGIN")
                conn.execute(sql)
                conn.execute("ROLLBACK")
                self.assert_state(conn, [(1, "orchid")], [(1, "orchid")], [], [])
                integrity(conn, 0)
                integrity(conn, 1)

    def test_rebuild_repairs_existing_index_not_writer_setting(self):
        with closing(connect()) as conn:
            conn.executescript(SCHEMA)
            conn.execute(REPLACE)
            self.assert_stale(conn)
            conn.execute("INSERT INTO search(search) VALUES('rebuild')")
            self.assert_clean(conn, ["insert"])
            self.assertEqual(conn.execute("PRAGMA recursive_triggers").fetchone(), (0,))

    def test_second_connection_has_its_own_setting(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "probe.db"
            with closing(connect(path, recursive=True)) as good:
                good.executescript(SCHEMA)
                with closing(connect(path, recursive=False)) as writer:
                    self.assertEqual(good.execute("PRAGMA recursive_triggers").fetchone(), (1,))
                    self.assertEqual(writer.execute("PRAGMA recursive_triggers").fetchone(), (0,))
                    writer.execute(REPLACE)
                # A fresh read on the correctly configured connection still sees the stale index.
                self.assert_stale(good)


if __name__ == "__main__":
    print(f"SQLite {sqlite3.sqlite_version}", flush=True)
    unittest.main()
