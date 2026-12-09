"""Isolierter Relay-Test: PostgreSQL-Outbox, SQLite-Empfaenger."""
from contextlib import closing
import os
from pathlib import Path
import sqlite3
import subprocess
import sys
import tempfile

from outbox_probe import guard, sql

EVENT = "worker-ready-1"


def deliver(target, *, deduplicate):
    # Der Test steuert die Zustellung sequenziell; kein Claim fuer mehrere Relays.
    pending = sql("SELECT event_id FROM relay_lab_outbox WHERE delivered = false;")
    if not pending:
        return None
    assert pending == [EVENT]
    with closing(sqlite3.connect(target)) as db, db:
        suffix = " ON CONFLICT(event_id) DO NOTHING" if deduplicate else ""
        db.execute("INSERT INTO effect(event_id) VALUES (?)" + suffix, (EVENT,))
    return EVENT


def count_effects(target):
    with closing(sqlite3.connect(target)) as db:
        return db.execute("SELECT count(*) FROM effect WHERE event_id=?", (EVENT,)).fetchone()[0]


def scenario(dedup):
    sql("TRUNCATE relay_lab_outbox; INSERT INTO relay_lab_outbox(event_id) VALUES ('worker-ready-1');")
    with tempfile.TemporaryDirectory() as work:
        target = Path(work) / "target.sqlite"
        with closing(sqlite3.connect(target)) as db, db:
            unique = " UNIQUE" if dedup else ""
            db.execute("CREATE TABLE effect(event_id TEXT NOT NULL" + unique + ");")
        child = subprocess.run([sys.executable, __file__, "--child", str(target), str(int(dedup))],
                               capture_output=True, timeout=15)
        assert child.returncode == 73 and not child.stdout, child.stderr
        assert count_effects(target) == 1
        assert sql("SELECT delivered FROM relay_lab_outbox;") == ["f"]
        assert deliver(target, deduplicate=dedup) == EVENT
        # Erst nach der Zustellung uebernimmt das Relay die Quittung.
        assert sql("""UPDATE relay_lab_outbox SET delivered=true
                    WHERE event_id='worker-ready-1' AND delivered=false RETURNING event_id;""") == [EVENT]
        assert sql("SELECT delivered FROM relay_lab_outbox;") == ["t"]
        assert deliver(target, deduplicate=dedup) is None
        return count_effects(target)


def main():
    guard()
    if len(sys.argv) == 4 and sys.argv[1] == "--child":
        assert deliver(Path(sys.argv[2]), deduplicate=sys.argv[3] == "1") == EVENT
        os._exit(73)  # Wirkung im Empfaenger ist committet, Outbox nicht quittiert.
    assert sys.argv[1:] == []
    sql("CREATE TABLE relay_lab_outbox(event_id text PRIMARY KEY, delivered bool NOT NULL DEFAULT false);")
    duplicated = scenario(False)
    unique = scenario(True)
    assert (duplicated, unique) == (2, 1)
    print("Nach Prozessende: Zielwirkung vorhanden, Outbox noch offen")
    print("Wiederholung ohne Deduplizierung: zwei Wirkungen")
    print("Mit stabiler Ereignis-ID und Deduplizierung: eine Wirkung")
    print("Nach Quittung: kein weiterer ausstehender Eintrag")


if __name__ == "__main__":
    main()
