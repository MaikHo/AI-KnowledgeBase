"""Synthetische SQLite-Probe: Revision, Widerruf und Scope vor Kontextaufbau."""
from contextlib import closing
from dataclasses import dataclass
from pathlib import Path
import sqlite3
import tempfile
import unittest


@dataclass(frozen=True)
class Candidate:
    scope: str
    key: str
    revision: int


def change(connection, candidate, text, *, withdrawn=False):
    """Erwartete Revision nach einer separaten Lesephase beim Schreiben prüfen."""
    with connection:
        count = connection.execute(
            """UPDATE memory SET revision = revision + 1, body = ?, withdrawn = ?
               WHERE scope = ? AND key = ? AND revision = ? AND withdrawn = 0""",
            (None if withdrawn else text, withdrawn,
             candidate.scope, candidate.key, candidate.revision),
        ).rowcount
    return count == 1


def context_for(connection, authorized_scope, candidates):
    """Der Scope kommt vom Host, nicht vom Suchtreffer oder Modell."""
    result = []
    # Ein gemeinsamer SQLite-Lesesnapshot für alle Kandidaten.
    connection.execute("BEGIN")
    try:
        for item in candidates:
            if item.scope != authorized_scope:
                continue
            row = connection.execute(
                """SELECT body, evidence FROM memory
                   WHERE scope = ? AND key = ? AND revision = ? AND withdrawn = 0""",
                (authorized_scope, item.key, item.revision),
            ).fetchone()
            if row:
                result.append(row)
        return result
    finally:
        connection.rollback()


class MemoryProjectionTests(unittest.TestCase):
    def setUp(self):
        folder = self.enterContext(tempfile.TemporaryDirectory())
        path = Path(folder, "memory.sqlite")
        self.first = self.enterContext(closing(sqlite3.connect(path)))
        self.second = self.enterContext(closing(sqlite3.connect(path)))
        with self.first:
            self.first.execute("""CREATE TABLE memory (
                scope TEXT NOT NULL, key TEXT NOT NULL, revision INTEGER NOT NULL,
                body TEXT, evidence TEXT NOT NULL, withdrawn INTEGER NOT NULL,
                PRIMARY KEY (scope, key))""")
            self.first.executemany("INSERT INTO memory VALUES (?, ?, ?, ?, ?, ?)", [
                ("a", "note", 1, "alt-a", "beleg-a", 0),
                ("b", "note", 1, "fremd-b", "beleg-b", 0),
            ])
        self.ref = Candidate("a", "note", 1)

    def test_two_workers_conflict_not_overwrite(self):
        def read_revision(conn):
            return conn.execute(
                "SELECT revision FROM memory WHERE scope = ? AND key = ?", ("a", "note")
            ).fetchone()[0]

        stale = [Candidate("a", "note", read_revision(conn)) for conn in (self.first, self.second)]
        self.assertEqual(stale, [self.ref, self.ref])
        self.assertTrue(change(self.first, stale[0], "korrigiert-a"))
        self.assertFalse(change(self.second, stale[1], "ueberschrieben-a"))
        self.assertEqual(context_for(self.second, "a", [Candidate("a", "note", 2)]),
                         [("korrigiert-a", "beleg-a")])

    def test_correction_discards_stale_index_candidate(self):
        self.assertTrue(change(self.first, self.ref, "korrigiert-a"))
        self.assertEqual(context_for(self.second, "a", [self.ref]), [])
        self.assertEqual(context_for(self.second, "a", [Candidate("a", "note", 2)]),
                         [("korrigiert-a", "beleg-a")])

    def test_withdrawal_even_at_current_revision_and_no_resurrection(self):
        self.assertTrue(change(self.first, self.ref, None, withdrawn=True))
        current = Candidate("a", "note", 2)
        self.assertFalse(change(self.second, self.ref, "wieder-a"))
        self.assertFalse(change(self.second, current, "wieder-a"))
        self.assertEqual(context_for(self.second, "a", [self.ref, current]), [])

    def test_same_id_in_two_scopes_filters_text_and_evidence(self):
        foreign = Candidate("b", "note", 1)
        self.assertEqual(context_for(self.second, "a", [foreign, self.ref]),
                         [("alt-a", "beleg-a")])
        self.assertEqual(context_for(self.second, "b", [self.ref, foreign]),
                         [("fremd-b", "beleg-b")])

    def test_unguarded_write_control_loses_correction(self):
        self.assertTrue(change(self.first, self.ref, "korrigiert-a"))
        with self.second:
            self.second.execute(
                "UPDATE memory SET revision = revision + 1, body = ? WHERE scope = ? AND key = ?",
                ("ueberschrieben-a", "a", "note"),
            )
        self.assertEqual(context_for(self.first, "a", [Candidate("a", "note", 3)]),
                         [("ueberschrieben-a", "beleg-a")])

    def test_unguarded_index_control_delivers_old_and_foreign(self):
        # Das Index-Faksimile hält alte Payloads; ohne Host-Gate landen sie im Prompt.
        unchecked = [(self.ref, "alt-a"), (Candidate("b", "note", 1), "fremd-b")]
        self.assertTrue(change(self.first, self.ref, "korrigiert-a"))
        self.assertEqual([body for _, body in unchecked], ["alt-a", "fremd-b"])
        self.assertEqual(context_for(self.second, "a", [item for item, _ in unchecked]), [])


if __name__ == "__main__":
    unittest.main()
