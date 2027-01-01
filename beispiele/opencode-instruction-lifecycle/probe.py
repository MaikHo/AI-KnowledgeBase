"""Small independent model of one directory in the pinned discovery path."""
from pathlib import Path
import json
import tempfile

LIMIT = 512 * 1024
NAMES = ("AGENTS.md", "CLAUDE.md")
ROOT = Path(__file__).resolve().parent


def setup(path: Path, value: str) -> None:
    if value in ("absent", "denied", "unavailable"):
        return
    data = b"x" * int(value[6:]) if value.startswith("bytes:") else value.encode()
    path.write_bytes(data)


def read(path: Path, value: str):
    # Explicit simulated filesystem outcomes, not permission/IO fault injection.
    if value == "unavailable":
        return "unavailable"
    if value in ("denied", "absent") or not path.is_file():
        return None
    with path.open("rb") as stream:
        data = stream.read(LIMIT + 1)
    if path.stat().st_size > LIMIT or len(data) > LIMIT:
        return None
    return path.name + ":" + (f"{len(data)}bytes" if not data or len(data) > 100 else data.decode())


def run(case):
    history = list(case["history"])
    seen = {record.split(":", 1)[0] for record in history}
    with tempfile.TemporaryDirectory(prefix="instruction-probe-") as tmp:
        folder = Path(tmp)
        values = (case["agents"], case["claude"])
        for name, value in zip(NAMES, values):
            setup(folder / name, value)
        stop = next((i for i, name in enumerate(NAMES) if name in seen), len(NAMES))
        selected = None
        if not case["direct"]:
            for name, value in zip(NAMES[:stop], values[:stop]):
                outcome = read(folder / name, value)
                if outcome is not None:
                    selected = outcome
                    break
        if selected is not None and selected != "unavailable":
            history.append(selected)
        return "|".join((case["id"], selected or "none", ",".join(history) or "-"))


actual = "\n".join(run(case) for case in json.loads((ROOT / "cases.json").read_text())) + "\n"
assert actual == (ROOT / "expected.txt").read_text(), actual
print(actual, end="")
