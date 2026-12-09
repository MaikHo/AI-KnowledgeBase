"""PostgreSQL 19: Auftrag und ausstehende Zustellung gemeinsam speichern."""
import os
import subprocess
import sys

BEFORE, AFTER = "before-commit", "after-commit"
BASE = [os.getenv("PSQL", "psql"), "-XAtq", "-v", "ON_ERROR_STOP=1"]
SCHEMA = """
CREATE TABLE outbox_lab_task (
  task_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  operation_key text UNIQUE NOT NULL,
  payload_digest text NOT NULL);
CREATE TABLE outbox_lab_pending (
  task_id bigint NOT NULL REFERENCES outbox_lab_task(task_id),
  kind text NOT NULL,
  PRIMARY KEY (task_id, kind));
"""


def guard():
    port = os.getenv("PGPORT", "")
    if (os.getenv("ALLOW_DISPOSABLE_PG") != "1"
            or os.getenv("PGHOST") != "127.0.0.1"
            or not port.isdecimal() or not 20000 <= int(port) <= 65535
            or os.getenv("PGHOSTADDR") or os.getenv("PGSERVICE")
            or not os.getenv("PGDATABASE", "").startswith("intake_lab")):
        raise RuntimeError("Nur in einem frischen, lokalen Testcluster starten.")


def sql(statement):
    return subprocess.run(BASE, input=statement, text=True, capture_output=True,
                          check=True, timeout=10).stdout.splitlines()


def save(key, *, commit):
    # Nur die beiden festen, synthetischen Testschluessel sind zulaessig.
    assert key in (BEFORE, AFTER)
    sql(f"""BEGIN;
      WITH accepted AS (
        INSERT INTO outbox_lab_task(operation_key, payload_digest) VALUES ('{key}', 'synthetic')
        ON CONFLICT (operation_key) DO SELECT RETURNING task_id, payload_digest
      )
      INSERT INTO outbox_lab_pending(task_id, kind)
      SELECT task_id, 'worker-ready' FROM accepted WHERE payload_digest='synthetic'
      ON CONFLICT (task_id, kind) DO NOTHING;
      {"COMMIT;" if commit else ""}
    """)
    # Ohne COMMIT wird die Transaktion beim Ende der psql-Verbindung verworfen.


def read_pending():
    return sql("""SELECT t.operation_key, t.task_id, p.kind
        FROM outbox_lab_task t LEFT JOIN outbox_lab_pending p USING (task_id)
        ORDER BY t.operation_key, p.kind;""")


def main():
    guard()
    if sys.argv[1:] == ["--child"]:
        save(AFTER, commit=True)
        os._exit(73)  # Simuliertes Prozessende nach Commit, vor eigener Quittung.
    assert sys.argv[1:] == []
    assert sql("SHOW server_version;")[0].startswith("19.")
    sql(SCHEMA)
    save(BEFORE, commit=False)
    assert sql("SELECT count(*) FROM outbox_lab_task; SELECT count(*) FROM outbox_lab_pending;") == ["0", "0"]
    print("Sitzungsende vor Commit: weder Auftrag noch Outbox-Eintrag")
    child = subprocess.run([sys.executable, __file__, "--child"],
                           capture_output=True, timeout=15)
    assert child.returncode == 73 and not child.stdout, child.stderr
    pending = read_pending()
    assert len(pending) == 1 and pending[0].startswith(AFTER + "|") and pending[0].endswith("|worker-ready")
    assert sql("SELECT count(*) FROM outbox_lab_pending;") == ["1"]
    print("Prozessende nach Commit: Auftrag und ausstehende Zustellung auffindbar")
    save(AFTER, commit=True)
    assert read_pending() == pending and sql("SELECT count(*) FROM outbox_lab_pending;") == ["1"]
    print("Wiederholung: dieselbe Auftrags-ID, weiterhin genau ein Outbox-Eintrag")


if __name__ == "__main__":
    main()
