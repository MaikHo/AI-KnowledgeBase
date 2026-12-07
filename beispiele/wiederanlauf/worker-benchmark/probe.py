"""Vergleicht Worker-Zahl und Transaktionsgrenzen mit synthetischen SQLite-Jobs."""
from concurrent.futures import ThreadPoolExecutor
from contextlib import closing, contextmanager
import json
from math import ceil
from pathlib import Path
import platform
import sqlite3
import statistics
import tempfile
import threading
import time

JOBS = 96
REPEATS = 5
BACKOFF_S = 0.0005
WORK_S = 0.0025
RUN_BUDGET_S = 10
CONFIGS = ((1, "none"), (4, "none"), (1, "outside"), (4, "outside"), (4, "inside"))


def open_db(path):
    conn = sqlite3.connect(path, timeout=0, isolation_level=None)
    conn.execute("PRAGMA synchronous=FULL")
    return conn


def percentile(values, percentile_fraction):
    ordered = sorted(values)
    return ordered[ceil(len(ordered) * percentile_fraction) - 1]


def measure(path, workers, work):
    with closing(open_db(path)) as db:
        if db.execute("PRAGMA journal_mode=WAL").fetchone()[0] != "wal":
            raise RuntimeError("WAL konnte nicht aktiviert werden")
        db.execute("CREATE TABLE job(id INTEGER PRIMARY KEY, state TEXT, owner INTEGER)")
        db.execute("BEGIN")
        db.executemany("INSERT INTO job VALUES(?, 'ready', NULL)", ((i,) for i in range(JOBS)))
        db.execute("COMMIT")

    begin = 0.0

    def start_clock():
        nonlocal begin
        begin = time.monotonic()

    barrier = threading.Barrier(workers + 1, action=start_clock, timeout=RUN_BUDGET_S)

    def worker(owner):
        busy = {"claim": 0, "finish": 0}
        receipts = []

        @contextmanager
        def tx(db, phase):
            while True:
                if time.monotonic() - begin > RUN_BUDGET_S:
                    raise TimeoutError(phase)
                try:
                    db.execute("BEGIN IMMEDIATE")
                    break
                except sqlite3.OperationalError as err:
                    if err.sqlite_errorcode != sqlite3.SQLITE_BUSY:
                        raise
                    busy[phase] += 1
                    time.sleep(BACKOFF_S)
            try:
                yield
                db.execute("COMMIT")
            except BaseException:
                if db.in_transaction:
                    db.execute("ROLLBACK")
                raise

        with closing(open_db(path)) as db:
            barrier.wait()
            while True:
                with tx(db, "claim"):
                    row = db.execute(
                        "UPDATE job SET state='running', owner=? WHERE id=(SELECT id FROM job"
                        " WHERE state='ready' ORDER BY id LIMIT 1) AND state='ready' RETURNING id",
                        (owner,),
                    ).fetchone()
                    if row is not None and work == "inside":
                        time.sleep(WORK_S)  # Simuliertes Warten ohne Zieleffekt, absichtliche Negativvariante.
                if row is None:
                    break
                claimed_at = time.monotonic()
                if work == "outside":
                    time.sleep(WORK_S)  # Synthetische externe Wartezeit, kein Synchronisationssignal.
                with tx(db, "finish"):
                    changed = db.execute(
                        "UPDATE job SET state='done' WHERE id=? AND owner=? AND state='running'",
                        (row[0], owner),
                    ).rowcount
                    if changed != 1:
                        raise RuntimeError("FINISH-OWNERSHIP")
                receipts.append((row[0], owner, (claimed_at - begin) * 1000))
        return receipts, busy

    with ThreadPoolExecutor(workers) as pool:
        futures = [pool.submit(worker, i) for i in range(workers)]
        barrier.wait()
        results = [f.result(timeout=RUN_BUDGET_S + 1) for f in futures]
        elapsed_s = time.monotonic() - begin
    receipts = [row for result, _ in results for row in result]
    if sorted(row[0] for row in receipts) != list(range(JOBS)):
        raise RuntimeError("CLAIM-PROGRESS")
    with closing(open_db(path)) as db:
        readback = list(db.execute("SELECT id, owner FROM job WHERE state='done' ORDER BY id"))
    if readback != sorted((ident, own) for ident, own, _ in receipts):
        raise RuntimeError("DURABLE-READBACK")
    latencies = [row[2] for row in receipts]
    return {
        "workers": workers,
        "work": work,
        "completed": len(receipts),
        "jobs_per_s": round(JOBS / elapsed_s, 1),
        "claim_p50_ms": round(statistics.median(latencies), 2),
        "claim_p95_ms": round(percentile(latencies, 0.95), 2),
        "busy_claim": sum(b["claim"] for _, b in results),
        "busy_finish": sum(b["finish"] for _, b in results),
    }


def main():
    report = {
        "machine": platform.machine(),
        "system": platform.system(),
        "python": platform.python_version(),
        "sqlite": sqlite3.sqlite_version,
        "config": {"jobs": JOBS, "repeats": REPEATS, "simulated_work_ms": WORK_S * 1000,
                   "begin_busy_backoff_ms": BACKOFF_S * 1000, "run_budget_s": RUN_BUDGET_S},
        "trials": [],
    }
    # Zyklische Reihenfolge begrenzt den Einfluss eines einzelnen Start-/Warmup-Effekts.
    with tempfile.TemporaryDirectory() as root:
        for i in range(REPEATS):
            for j, (workers, work) in enumerate(CONFIGS[i:] + CONFIGS[:i]):
                report["trials"].append(measure(Path(root) / f"{i}-{j}.sqlite", workers, work))
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
