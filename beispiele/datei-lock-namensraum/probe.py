"""Isolated ordinary-folder probe; no source files and no elevated permissions."""
import errno, fcntl, json, os, pathlib, signal, subprocess, sys, tempfile

# A separate process, no inherited file descriptor, attempts exactly one operation.
if len(sys.argv) > 1:
    operation, root = sys.argv[1:]
    root = pathlib.Path(root)
    src, alias, replacement = root / "source.md", root / "alias.md", root / "replacement.md"
    try:
        if operation == "open":
            fd = os.open(src, os.O_RDONLY | os.O_NONBLOCK)
            os.close(fd)
        elif operation == "hardlink":
            os.link(src, alias)
        elif operation == "rename":
            os.rename(src, alias)
        elif operation == "replace":
            os.replace(replacement, src)
        else:
            raise ValueError(operation)
        result = "success"
    except OSError as exc:
        result = errno.errorcode[exc.errno]
    print(json.dumps({"result": result}))
    sys.exit()

# SIGIO from a conflicting open must not terminate the lease holder.
signal.signal(signal.SIGIO, lambda _sig, _frame: None)
results = []
for operation in ("open", "hardlink", "rename", "replace"):
    # Use ordinary files on the regular workspace filesystem, not tmpfs.
    with tempfile.TemporaryDirectory(dir=pathlib.Path(__file__).parent) as tmp:
        root = pathlib.Path(tmp)
        src, alias, replacement = root / "source.md", root / "alias.md", root / "replacement.md"
        src.write_bytes(b"ORIGINAL")
        replacement.write_bytes(b"EXTERNAL")
        fd = os.open(src, os.O_RDWR | os.O_CLOEXEC)
        try:
            fcntl.fcntl(fd, fcntl.F_SETLEASE, fcntl.F_WRLCK)
            before = fcntl.fcntl(fd, fcntl.F_GETLEASE)
            assert before == fcntl.F_WRLCK
            child = subprocess.run([sys.executable, __file__, operation, str(root)], check=True,
                                   capture_output=True, text=True, timeout=5)
            result = json.loads(child.stdout)["result"]
            after = fcntl.fcntl(fd, fcntl.F_GETLEASE)
            held = os.fstat(fd)
            source_exists = src.exists()
            alias_exists = alias.exists()
            source_is_original = source_exists and os.stat(src).st_ino == held.st_ino
            alias_is_original = alias_exists and os.stat(alias).st_ino == held.st_ino
            held_bytes = os.pread(fd, 8, 0).decode()
            # Release before opening any surviving pathname ourselves.
            fcntl.fcntl(fd, fcntl.F_SETLEASE, fcntl.F_UNLCK)
            source_bytes = src.read_bytes().decode() if source_exists else None
            alias_bytes = alias.read_bytes().decode() if alias_exists else None
            results.append(dict(operation=operation, child=result,
                                lease_before=before, lease_after=after,
                                source_is_original=source_is_original, alias_is_original=alias_is_original,
                                held_links=held.st_nlink, held_bytes=held_bytes,
                                source_bytes=source_bytes, alias_bytes=alias_bytes))
        finally:
            os.close(fd)
print(json.dumps(results, indent=2))
# No content writes through the leased handle; negative capability test only.
assert results[0]["child"] in {"EAGAIN", "EWOULDBLOCK"}, results[0]
assert all(r["held_bytes"]=="ORIGINAL" for r in results)
assert results[1]["child"]=="success" and results[1]["alias_is_original"] and results[1]["held_links"]==2
assert results[2]["child"]=="success" and not results[2]["source_is_original"] and results[2]["alias_is_original"]
assert results[3]["child"]=="success" and not results[3]["source_is_original"] and results[3]["source_bytes"]=="EXTERNAL"
assert all(r["lease_after"]==fcntl.F_WRLCK for r in results[1:])
