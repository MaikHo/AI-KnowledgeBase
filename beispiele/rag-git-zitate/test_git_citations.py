"""Reale Git- und FTS5-Fixture; keine fremden Repositories oder Modellaufrufe."""
from contextlib import closing
from dataclasses import dataclass
from pathlib import Path
import sqlite3
import subprocess
import tempfile
import unittest


@dataclass(frozen=True)
class Candidate:
    path: str
    indexed_commit: str
    indexed_blob: str
    first: int
    last: int


def git(repo, *args, check=True):
    return subprocess.run(
        ["git", "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
         "-c", "commit.gpgsign=false", *args], cwd=repo, check=check,
        text=True, capture_output=True, timeout=5,
    )


def materialize(repo, snapshot, candidate):
    """Prüft nur die aktuelle Git-Quelle, keine Nutzungsberechtigung."""
    target = f"{snapshot}:{candidate.path}"
    probe = git(repo, "rev-parse", "--verify", target, check=False)
    if probe.returncode:
        return "missing", None
    if probe.stdout.strip() != candidate.indexed_blob:
        return "changed", None
    lines = git(repo, "show", target).stdout.splitlines()
    if not 1 <= candidate.first <= candidate.last <= len(lines):
        return "invalid_range", None
    return "current", (snapshot, candidate.path, candidate.first, candidate.last,
                       "\n".join(lines[candidate.first-1:candidate.last]))


class GitCitationTests(unittest.TestCase):
    def setUp(self):
        self.repo = Path(self.enterContext(tempfile.TemporaryDirectory()))
        git(self.repo, "init", "-q")
        self.paths = ("stable.md", "updated.md", "removed.md", "before-rename.md")
        for path in self.paths:
            self.write(path, "## Freigabe\nmarkeralt " + path + "\n")
        # Gleichnamige H2s sind absichtlich kein eindeutiger Zitatschlüssel.
        self.write("stable.md", "## Freigabe\nmarkeralt stabil\n## Freigabe\nzweiter Abschnitt\n")
        self.indexed = self.commit("S0")
        self.db = self.enterContext(closing(sqlite3.connect(":memory:")))
        self.db.execute("""CREATE VIRTUAL TABLE docs USING fts5(
            path UNINDEXED, snapshot UNINDEXED, blob UNINDEXED,
            first UNINDEXED, last UNINDEXED, body)""")
        for path in self.paths:
            loc = f"{self.indexed}:{path}"
            self.db.execute("INSERT INTO docs VALUES (?, ?, ?, ?, ?, ?)", (
                path, self.indexed, git(self.repo, "rev-parse", loc).stdout.strip(),
                1, 2, "\n".join(git(self.repo, "show", loc).stdout.splitlines()[:2]),
            ))
        self.write("updated.md", "## Freigabe\nmarkerneu aktualisiert\n")
        (self.repo/"removed.md").unlink()
        (self.repo/"before-rename.md").rename(self.repo/"after-rename.md")
        self.current = self.commit("S1")
        self.hits = [Candidate(*row) for row in self.db.execute(
            "SELECT path,snapshot,blob,first,last FROM docs WHERE docs MATCH ? ORDER BY path", ("markeralt",),
        )]

    def write(self, name, data):
        (self.repo/name).write_text(data, encoding="utf-8")

    def commit(self, msg):
        git(self.repo, "add", "-A")
        git(self.repo, "commit", "-qm", msg)
        return git(self.repo, "rev-parse", "HEAD").stdout.strip()

    def test_blind_index_and_commit_equality_are_different_errors(self):
        self.assertEqual(len(self.hits), 4)
        self.assertEqual([x.path for x in self.hits if x.indexed_commit == self.current], [])
        checked = {hit.path: materialize(self.repo, self.current, hit)[0] for hit in self.hits}
        self.assertEqual(checked, {"stable.md": "current", "updated.md": "changed",
                                  "removed.md": "missing", "before-rename.md": "missing"})

    def test_unrelated_commit_does_not_invalidate_same_path_and_blob(self):
        self.write("meta.txt", "unrelated\n")
        current = self.commit("S2")
        hit = next(x for x in self.hits if x.path == "stable.md")
        status, citation = materialize(self.repo, current, hit)
        self.assertEqual(status, "current")
        self.assertEqual(citation, (current, "stable.md", 1, 2, "## Freigabe\nmarkeralt stabil"))

    def test_historical_source_still_exists_but_is_not_current(self):
        hit = next(x for x in self.hits if x.path == "removed.md")
        self.assertIn("markeralt", git(self.repo, "show", f"{self.indexed}:{hit.path}").stdout)
        self.assertEqual(materialize(self.repo, self.current, hit), ("missing", None))

    def test_invalid_line_range_is_not_a_citation(self):
        hit = next(x for x in self.hits if x.path == "stable.md")
        bad = Candidate(hit.path, hit.indexed_commit, hit.indexed_blob, 2, 99)
        self.assertEqual(materialize(self.repo, self.current, bad), ("invalid_range", None))
