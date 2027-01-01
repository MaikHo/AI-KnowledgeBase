"""Independent synthetic evidence gate, not the OpenCode runtime."""
from hashlib import sha256
from pathlib import Path
from tempfile import TemporaryDirectory

LIMIT = 16  # Demonstration-only application budget.
SMALL = "ok 😀".encode()
FULL = b"start\n" + b"x" * 24 + b"\nend"
PREVIEW = b"start...end"


def verify(flag, inline, artifact, expected, allowed=True, expired=False):
    # The expected bytes stand for a trusted manifest, not tool metadata.
    if not allowed or expired:
        return "denied", 0
    if len(inline) > LIMIT:
        return "inline-budget", 0
    if flag is False:
        return ("verified-inline" if len(inline) == len(expected) and sha256(inline).digest() ==
                sha256(expected).digest() else "digest-mismatch"), 0
    if flag is not True:
        return "unconfirmed", 0
    if artifact is None:
        return "no-reference", 0
    try:
        actual = artifact.read_bytes()
    except OSError:
        return "unavailable", 1
    return ("verified-artifact" if len(actual) == len(expected) and
            sha256(actual).digest() == sha256(expected).digest()
            else "digest-mismatch"), 1


with TemporaryDirectory() as temp:
    root = Path(temp)
    artifact = root / "output.txt"
    artifact.write_bytes(FULL)
    corrupt = root / "changed.txt"
    corrupt.write_bytes(FULL.replace(b"x", b"y"))
    obstacle = root / "not-directory"
    obstacle.write_bytes(b"file")
    try:
        (obstacle / "output.txt").write_bytes(FULL)
        raise AssertionError("unexpected save success")
    except OSError:
        pass
    cases = [
        ("inline-valid", (False, SMALL, None, SMALL), ("verified-inline", 0)),
        ("inline-oversize-marked-false", (False, FULL, None, FULL), ("inline-budget", 0)),
        ("inline-wrong-digest", (False, b"wrong", None, SMALL), ("digest-mismatch", 0)),
        ("metadata-missing", (None, SMALL, None, SMALL), ("unconfirmed", 0)),
        ("save-failed-no-reference", (True, PREVIEW, None, FULL), ("no-reference", 0)),
        ("artifact-valid", (True, PREVIEW, artifact, FULL), ("verified-artifact", 1)),
        ("artifact-missing", (True, PREVIEW, root / "missing", FULL), ("unavailable", 1)),
        ("artifact-changed-same-length", (True, PREVIEW, corrupt, FULL), ("digest-mismatch", 1)),
        ("scope-denied", (True, PREVIEW, artifact, FULL, False), ("denied", 0)),
        ("expired", (True, PREVIEW, artifact, FULL, True, True), ("denied", 0)),
    ]
    for name, args, expected in cases:
        actual = verify(*args)
        assert actual == expected, (name, actual)
        print(f"{name}|{actual[0]}|reads={actual[1]}")
    artifact.unlink()
    assert verify(True, PREVIEW, artifact, FULL) == ("unavailable", 1)
    print("artifact-deleted-after-read|unavailable|reads=1")
