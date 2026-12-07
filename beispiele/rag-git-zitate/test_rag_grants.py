"""Synthetische RAG-Regression: FTS-Kandidat ist keine aktuelle Freigabe."""
from contextlib import closing
from dataclasses import dataclass
from pathlib import Path
import sqlite3
import tempfile
import unittest


@dataclass(frozen=True)
class Candidate:
    doc: int
    generation: int


def retrieve(conn: sqlite3.Connection, principal: str) -> list[Candidate]:
    # Kandidaten nur als Referenzen; Text bleibt innerhalb der DB.
    return [
        Candidate(*row)
        for row in conn.execute(
            """SELECT docs.rowid, grants.generation
               FROM docs JOIN grants ON grants.doc = docs.rowid
               WHERE docs MATCH ? AND grants.principal = ? AND grants.active = 1
               ORDER BY docs.rowid""",
            ("anker", principal),
        )
    ]


def load_if_current(
    conn: sqlite3.Connection, principal: str, candidate: Candidate
) -> str | None:
    row = conn.execute(
        """SELECT docs.body FROM docs JOIN grants ON grants.doc = docs.rowid
           WHERE docs.rowid = ? AND grants.principal = ?
             AND grants.active = 1 AND grants.generation = ?""",
        (candidate.doc, principal, candidate.generation),
    ).fetchone()
    return row[0] if row is not None else None


def build_context(db: Path, principal: str, refs: list[Candidate]) -> list[str]:
    with closing(sqlite3.connect(db)) as fresh:
        return [
            body for ref in refs
            if (body := load_if_current(fresh, principal, ref)) is not None
        ]


class RevocationTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.db = Path(temp.name) / "fixture.sqlite"
        self.reader = sqlite3.connect(self.db)
        self.addCleanup(self.reader.close)
        self.writer = sqlite3.connect(self.db)
        self.addCleanup(self.writer.close)
        self.assertEqual(self.writer.execute("PRAGMA journal_mode=WAL").fetchone()[0], "wal")
        self.writer.executescript(
            """
            CREATE VIRTUAL TABLE docs USING fts5(body);
            CREATE TABLE grants (
                doc INTEGER NOT NULL,
                principal TEXT NOT NULL,
                active INTEGER NOT NULL CHECK(active IN (0, 1)),
                generation INTEGER NOT NULL,
                PRIMARY KEY(doc, principal)
            );
            INSERT INTO docs(rowid, body) VALUES (1, 'anker blau'), (2, 'anker gruen');
            INSERT INTO grants VALUES (1, 'alice', 1, 1), (2, 'bob', 1, 1);
            """
        )

    def change_grant(self, active):
        with self.writer:
            result = self.writer.execute(
                """UPDATE grants SET active = ?, generation = generation + 1
                   WHERE doc = 1 AND principal = 'alice'""",
                (active,),
            )
            self.assertEqual(result.rowcount, 1)

    def test_allowed_and_cross_principal(self):
        self.assertEqual(retrieve(self.reader, "alice"), [Candidate(1, 1)])
        self.assertEqual(retrieve(self.reader, "bob"), [Candidate(2, 1)])
        refs = retrieve(self.reader, "alice")
        self.assertEqual(build_context(self.db, "alice", refs), ["anker blau"])
        self.assertEqual(build_context(self.db, "bob", refs), [])

    def test_revoked_before_retrieval_without_reindex(self):
        self.change_grant(0)
        self.assertEqual(retrieve(self.reader, "alice"), [])
        self.assertEqual(
            self.reader.execute("SELECT COUNT(*) FROM docs WHERE docs MATCH 'anker'").fetchone()[0],
            2,
        )
        self.assertEqual(build_context(self.db, "bob", retrieve(self.reader, "bob")), ["anker gruen"])

    def test_revoked_after_retrieval(self):
        refs = retrieve(self.reader, "alice")
        self.assertEqual(refs, [Candidate(1, 1)])
        self.change_grant(0)
        self.assertEqual(build_context(self.db, "alice", refs), [])

    def test_wal_snapshot_is_not_a_fresh_recheck(self):
        self.reader.execute("BEGIN")
        refs = retrieve(self.reader, "alice")
        self.assertEqual(refs, [Candidate(1, 1)])
        self.change_grant(0)
        # Derselbe alte Snapshot sieht die inzwischen widerrufene Freigabe.
        self.assertEqual(load_if_current(self.reader, "alice", refs[0]), "anker blau")
        self.assertEqual(build_context(self.db, "alice", refs), [])
        self.reader.rollback()
        self.assertEqual(retrieve(self.reader, "alice"), [])

    def test_regrant_does_not_revive_old_reference(self):
        refs = retrieve(self.reader, "alice")
        self.change_grant(0)
        self.change_grant(1)
        self.assertEqual(build_context(self.db, "alice", refs), [])
        current = retrieve(self.reader, "alice")
        self.assertEqual(current, [Candidate(1, 3)])
        self.assertEqual(build_context(self.db, "alice", current), ["anker blau"])


if __name__ == "__main__":
    unittest.main()
