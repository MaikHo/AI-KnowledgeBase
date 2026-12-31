"""Small synthetic contract model, not OpenCode or its snapshot implementation."""
import json
import sqlite3
import tempfile
from contextlib import closing
from pathlib import Path


class Lab:
    """A closed test fixture: only three known paths, two private SQLite databases."""

    names = ("tracked.txt", "renamed.txt", "unrelated.txt")

    def __init__(self, base: Path):
        self.root = base / "workspace"
        self.root.mkdir()
        self.put("tracked.txt", "base")
        self.put("unrelated.txt", "independent")
        self.trees = {"before": self.capture()}
        self.put("tracked.txt", "assistant-one")
        self.trees["second"] = self.capture()
        self.put("tracked.txt", "assistant-two")
        # An explicitly separate target, not part of the workspace or session projection.
        with closing(sqlite3.connect(base / "external.db")) as target, target:
            target.execute("CREATE TABLE effect(id TEXT PRIMARY KEY)")
            target.execute("INSERT INTO effect VALUES ('op-1')")
        self.target_path = base / "external.db"
        self.session_path = base / "session.db"
        with closing(sqlite3.connect(self.session_path)) as db, db:
            db.executescript("""
                CREATE TABLE messages(seq INTEGER PRIMARY KEY, kind TEXT);
                INSERT INTO messages VALUES (1,'user'),(2,'assistant'),(3,'user'),
                                            (4,'assistant'),(5,'assistant');
                CREATE TABLE inbox(seq INTEGER PRIMARY KEY);
                INSERT INTO inbox VALUES (1),(3),(5);
            """)
        # Synthetic rows already in increasing sequence order; two touch the same path.
        self.steps = [(4, "before", ("tracked.txt",)), (5, "second", ("tracked.txt",))]
        self.revert = None

    def put(self, name, value):
        assert name in self.names
        p = self.root / name
        if value is None:
            p.unlink(missing_ok=True)
        else:
            p.write_text(value, encoding="utf-8")

    def get(self, name):
        assert name in self.names
        p = self.root / name
        return p.read_text(encoding="utf-8") if p.exists() else None

    def capture(self):
        return {name: self.get(name) for name in self.names}

    def restore(self, plan):
        for name, value in plan.items():
            self.put(name, value)

    def stage(self, boundary, files=True):
        # Model only the pinned source's selected path-plan rules. No Git implementation,
        # ignore processing, permissions, history replay, cancellation, or error recovery.
        with closing(sqlite3.connect(self.session_path)) as db, db:
            if db.execute("SELECT 1 FROM messages WHERE seq=?", (boundary,)).fetchone() is None:
                raise ValueError("unknown boundary")
        next_paths = {}
        if files:
            for seq, tree, names in self.steps:
                if seq > boundary:
                    for name in names:
                        next_paths.setdefault(name, self.trees[tree][name])
        original = self.revert["original"] if self.revert else None
        if files and original is None:
            original = self.capture()
        plan = {}
        if original is not None and self.revert:
            plan.update({name: original[name] for name in self.revert["changed"]})
        if files:
            plan.update(next_paths)
        self.restore(plan)
        changed = (
            [name for name in next_paths if self.get(name) != original[name]]
            if files and original is not None else []
        )
        self.revert = {"boundary": boundary, "original": original if files else None, "changed": changed}

    def clear(self):
        if self.revert and self.revert["original"] is not None:
            self.restore({name: self.revert["original"][name] for name in self.revert["changed"]})
        self.revert = None

    def commit(self):
        # A local projection of the inclusive boundary, not the OpenCode event store.
        assert self.revert is not None
        boundary = self.revert["boundary"]
        with closing(sqlite3.connect(self.session_path)) as db, db:
            db.execute("DELETE FROM messages WHERE seq>=?", (boundary,))
            db.execute("DELETE FROM inbox WHERE seq>=?", (boundary,))
        self.revert = None

    def state(self):
        with closing(sqlite3.connect(self.session_path)) as db, db:
            messages = [row[0] for row in db.execute("SELECT seq FROM messages ORDER BY seq")]
            inbox = [row[0] for row in db.execute("SELECT seq FROM inbox ORDER BY seq")]
        with closing(sqlite3.connect(self.target_path)) as db, db:
            effects = [row[0] for row in db.execute("SELECT id FROM effect ORDER BY id")]
        return {
            "file": self.get("tracked.txt"), "renamed": self.get("renamed.txt"),
            "other": self.get("unrelated.txt"), "messages": messages, "inbox": inbox,
            "external_effects": effects, "staged_paths": self.revert["changed"] if self.revert else None,
        }


def run(name, action, **expected):
    with tempfile.TemporaryDirectory(prefix="revert-contract-") as tmp:
        lab = Lab(Path(tmp))
        action(lab)
        state = lab.state()
        for key, value in expected.items():
            assert state[key] == value, (name, key, state[key], value)
        assert state["external_effects"] == ["op-1"], (name, state)
        print(json.dumps({"case": name, **state}, sort_keys=True))


def full(lab):
    lab.put("unrelated.txt", "later-other")
    lab.stage(3)


def metadata_then_full_then_clear(lab):
    lab.stage(3, files=False)
    lab.put("tracked.txt", "user-before-file-stage")
    lab.stage(3)
    assert lab.get("tracked.txt") == "base"
    lab.clear()


def late_edit_after_stage(lab):
    lab.stage(3)
    lab.put("tracked.txt", "user-after-file-stage")
    lab.put("unrelated.txt", "later-other")
    lab.clear()


def replace_with_metadata(lab):
    lab.stage(3)
    assert lab.get("tracked.txt") == "base"
    lab.stage(3, files=False)


def metadata_commit(lab):
    lab.stage(3, files=False)
    lab.commit()


def full_commit(lab):
    lab.stage(3)
    lab.commit()


def rename_then_clear(lab):
    lab.put("tracked.txt", None)
    lab.put("renamed.txt", "base")
    lab.steps = [(4, "before", ("tracked.txt", "renamed.txt"))]
    lab.stage(3)
    assert (lab.get("tracked.txt"), lab.get("renamed.txt")) == ("base", None)
    lab.clear()


def bad_boundary(lab):
    try:
        lab.stage(99)
    except ValueError:
        pass
    else:
        raise AssertionError("invalid boundary was accepted")


if __name__ == "__main__":
    run("initial-metadata-only", lambda l: l.stage(3, files=False),
        file="assistant-two", staged_paths=[], messages=[1, 2, 3, 4, 5])
    run("first-touched-path-and-unrelated", full,
        file="base", other="later-other", staged_paths=["tracked.txt"], messages=[1, 2, 3, 4, 5])
    run("metadata-then-file-stage-clear", metadata_then_full_then_clear,
        file="user-before-file-stage", staged_paths=None)
    run("late-edit-in-same-path-clear", late_edit_after_stage,
        file="assistant-two", other="later-other", staged_paths=None)
    run("replace-file-stage-with-metadata", replace_with_metadata,
        file="assistant-two", staged_paths=[])
    run("metadata-commit", metadata_commit, file="assistant-two",
        messages=[1, 2], inbox=[1], staged_paths=None)
    run("full-commit", full_commit, file="base", messages=[1, 2], inbox=[1], staged_paths=None)
    run("rename-clear", rename_then_clear, file=None, renamed="base", staged_paths=None)
    run("unknown-boundary", bad_boundary, file="assistant-two",
        messages=[1, 2, 3, 4, 5], staged_paths=None)
