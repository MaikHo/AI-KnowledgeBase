"""Vergleicht drei PostgreSQL-Uhren bei einer echten Zeilensperre."""
import time

from intake_probe import Session
from outbox_probe import guard


def wait_for(db, sql, description):
    end = time.monotonic() + 6
    while db.sql(sql) != ["t"]:
        if time.monotonic() >= end:
            raise TimeoutError(description)
        time.sleep(0.01)  # Abfrageabstand, keine Annahme ueber die Reihenfolge.


def main():
    guard()
    a, b, obs = sessions = [Session() for _ in range(3)]
    try:
        version = obs.sql("SHOW server_version;")[0]
        assert version.startswith("19."), version
        obs.sql("""CREATE TABLE clock_lab (
          id int PRIMARY KEY, lease_until timestamptz NOT NULL,
          owner text NOT NULL, generation int NOT NULL);
          INSERT INTO clock_lab VALUES (1, clock_timestamp() + interval '2 seconds', 'A', 1);""")
        apid = int(a.sql("SELECT pg_backend_pid();")[0])
        bpid = int(b.sql("SELECT pg_backend_pid();")[0])
        a.sql("BEGIN;")
        assert a.sql("SELECT id FROM clock_lab WHERE id=1 FOR UPDATE;") == ["1"]
        b.sql("BEGIN ISOLATION LEVEL READ COMMITTED;")
        b.send("""WITH locked AS MATERIALIZED (
          SELECT lease_until FROM clock_lab WHERE id=1 FOR UPDATE
        )
        SELECT now() < lease_until, statement_timestamp() < lease_until,
               lease_until <= clock_timestamp()
        FROM locked;""")
        wait_for(obs, f"SELECT {apid}=ANY(pg_blocking_pids({bpid}));",
                 "B wartet nicht auf A")
        wait_for(obs, "SELECT lease_until <= clock_timestamp() FROM clock_lab WHERE id=1;",
                 "Ablaufzeit nicht erreicht")
        a.sql("COMMIT;")
        clocks = b.receive()
        assert clocks == ["t|t|t"], f"ZEITBASIS: {clocks!r}"
        print("B wartet nachweislich auf A und erhaelt die Sperre erst nach Ablauf")
        print("Transaktions- und Befehlsstart vor Ablauf, aktuelle DB-Zeit ab Ablauf")
        changed = b.sql("""WITH sampled AS MATERIALIZED (
          SELECT clock_timestamp() AS checked_at
        )
        UPDATE clock_lab SET lease_until=checked_at+interval '2 seconds'
        FROM sampled WHERE id=1 AND owner='A' AND generation=1 AND lease_until>checked_at
        RETURNING id;""")
        assert changed == [], f"ABGELAUFENE-LEASE: {changed!r}"
        b.sql("COMMIT;")
        assert obs.sql("SELECT owner, generation, lease_until <= clock_timestamp() FROM clock_lab;") == ["A|1|t"]
        print("Heartbeat nach Sperrerwerb verworfen; gespeicherte Lease bleibt abgelaufen")
    finally:
        for session in sessions:
            session.close()


if __name__ == "__main__":
    main()
