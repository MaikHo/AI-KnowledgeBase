"""Offene, synthetische Ankunftsspur gegen eine lokale SQLite-WAL-Queue."""
import json
import math
import platform
import queue
import sqlite3
import tempfile
import threading
import time
from contextlib import closing
from pathlib import Path

MS = 1_000_000
SERVICE = 0.020
CAP = 12
TRACE = [(i * 16, "vor") for i in range(48)] + [
    (768 + i * 2, "spitze") for i in range(120)
] + [(1008 + i * 16, "nach") for i in range(48)]
POLICIES = [(1, None), (4, None), (4, CAP)]


def connect(path):
    c = sqlite3.connect(path, timeout=1.0, isolation_level=None)
    c.execute("PRAGMA synchronous=FULL")
    return c


def must(condition, label):
    if not condition:
        raise AssertionError(label)


def admit(c, jid, cap):
    c.execute("BEGIN IMMEDIATE")
    active = c.execute("SELECT COUNT(*) FROM job WHERE state != 'done'").fetchone()[0]
    accepted = cap is None or active < cap
    if accepted:
        c.execute("INSERT INTO job(id,state) VALUES (?, 'new')", (jid,))
    c.commit()
    return accepted, active + int(accepted)


def work(path, owner, ready, active, errors):
    try:
        with closing(connect(path)) as c:
            ready.put(owner)
            while active.is_set():
                if c.execute("SELECT id FROM job WHERE state='new' LIMIT 1").fetchone() is None:
                    time.sleep(0.001)
                    continue
                c.execute("BEGIN IMMEDIATE")
                row = c.execute(
                    "SELECT id FROM job WHERE state='new' ORDER BY id LIMIT 1"
                ).fetchone()
                if row:
                    jid = row[0]
                    claim = time.monotonic_ns()
                    c.execute(
                        "UPDATE job SET state='running',owner=?,claim=? WHERE id=?",
                        (owner, claim, jid),
                    )
                c.commit()
                if not row:
                    continue
                time.sleep(SERVICE)
                done = time.monotonic_ns()
                n = c.execute(
                    "UPDATE job SET state='done',finished=? "
                    "WHERE id=? AND owner=? AND state='running'",
                    (done, jid, owner),
                ).rowcount
                must(n == 1, "OWNER")
    except Exception as e:
        errors.put(e)
        active.clear()


def p95(values):
    if not values:
        return None
    return round(sorted(values)[math.ceil(len(values) * 0.95) - 1] / MS, 1)


def run(path, workers, cap):
    with closing(connect(path)) as c:
        must(c.execute("PRAGMA journal_mode=WAL").fetchone()[0] == "wal", "WAL")
        c.execute(
            "CREATE TABLE job(id INTEGER PRIMARY KEY,state TEXT NOT NULL,"
            "owner INTEGER,claim INTEGER,finished INTEGER)"
        )
    active = threading.Event()
    active.set()
    ready, errors = queue.SimpleQueue(), queue.SimpleQueue()
    threads = [
        threading.Thread(target=work, args=(path, i, ready, active, errors))
        for i in range(workers)
    ]
    for thread in threads:
        thread.start()
    offers = {}
    high = 0
    try:
        for _ in threads:
            ready.get(timeout=2)
        with closing(connect(path)) as c:
            t0 = time.monotonic_ns() + 50 * MS
            for jid, (offset, phase) in enumerate(TRACE):
                due = t0 + offset * MS
                remaining = (due - time.monotonic_ns()) / 1e9
                if remaining > 0:
                    time.sleep(remaining)
                start = time.monotonic_ns()
                allowed, size = admit(c, jid, cap)
                high = max(high, size)
                offers[jid] = (due, phase, allowed, start - due)
            limit = time.monotonic() + 8
            while c.execute("SELECT COUNT(*) FROM job WHERE state != 'done'").fetchone()[0]:
                if not errors.empty():
                    raise errors.get()
                must(time.monotonic() < limit, "DRAIN-TIMEOUT")
                time.sleep(0.010)
    finally:
        active.clear()
        for thread in threads:
            thread.join(2)
        must(not any(t.is_alive() for t in threads), "THREAD-LEAK")
    if not errors.empty():
        raise errors.get()
    with closing(connect(path)) as c:
        rows = {
            jid: (state, owner, claim, done)
            for jid, state, owner, claim, done in c.execute(
                "SELECT id,state,owner,claim,finished FROM job"
            )
        }
    must(set(rows) == {j for j, v in offers.items() if v[2]}, "ADMISSION-READBACK")
    must(all(r[0] == "done" and 0 <= r[1] < workers and
             offers[j][0] <= r[2] <= r[3] for j, r in rows.items()), "COMPLETION")
    must(cap is None or high <= cap, "ADMISSION-CAP")
    must(cap is not None or len(rows) == len(TRACE), "BASELINE")
    must(cap is None or len(rows) < len(TRACE), "NO-OVERLOAD-IN-TRACE")
    lag = p95([v[3] for v in offers.values()])
    must(lag <= 10, "PRODUCER-LAG")
    return {
        "workers": workers, "cap_pending_plus_running": cap,
        "max_pending_plus_running_at_admission": high,
        "producer_p95_lag_ms": lag,
        "phases": {
            phase: {
                "offered": sum(v[1] == phase for v in offers.values()),
                "completed": len(js),
                "rejected": sum(v[1] == phase and not v[2] for v in offers.values()),
                "p95_due_to_claim_attempt_ms": p95([rows[j][2] - offers[j][0] for j in js]),
                "p95_due_to_finish_attempt_ms": p95([rows[j][3] - offers[j][0] for j in js]),
            }
            for phase in ("vor", "spitze", "nach")
            for js in [[j for j in rows if offers[j][1] == phase]]
        },
    }


if __name__ == "__main__":
    with tempfile.TemporaryDirectory(prefix="queue-burst-") as root:
        print(json.dumps({
            "python": platform.python_version(),
            "sqlite": sqlite3.sqlite_version,
            "service_ms": round(SERVICE * 1000),
            "cases": [run(Path(root) / f"{n}.sqlite", *spec)
                      for n, spec in enumerate(POLICIES)],
        }, indent=2))
