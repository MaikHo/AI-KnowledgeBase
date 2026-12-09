"""Lease-Verlaengerung nur fuer den noch gueltigen Versuch."""
from intake_probe import Session
from outbox_probe import guard
from worker_claim_probe import claim, finish


def heartbeat(db, job, generation, now):
    assert all(type(x) is int for x in (job, generation, now))
    return db.sql(f"""
      UPDATE claim_lab_job
      SET lease_until = greatest(lease_until, {now}+10)
      WHERE id={job} AND owner='A' AND generation={generation}
        AND NOT done AND lease_until>{now}
      RETURNING lease_until;
    """)


def main():
    guard()
    a, b, obs = sessions = [Session() for _ in range(3)]
    try:
        assert obs.sql("SHOW server_version;")[0].startswith("19.")
        obs.sql("""CREATE TABLE claim_lab_job (
          id int PRIMARY KEY, owner text, generation int NOT NULL DEFAULT 0,
          lease_until int, done bool NOT NULL DEFAULT false);
          INSERT INTO claim_lab_job(id) VALUES (1);""")

        assert claim(a, "A", 0) == ["1|1"]
        assert heartbeat(a, 1, 1, 6) == ["16"]
        assert heartbeat(a, 1, 1, 5) == ["16"]  # aelterer synthetischer Zeitwert
        assert claim(b, "A", 15) == []
        assert obs.sql("SELECT generation, lease_until FROM claim_lab_job;") == ["1|16"]
        print("Gueltige Lease verlaengert, aelterer Zeitpunkt verkuerzt sie nicht")

        assert heartbeat(a, 1, 1, 16) == []
        assert obs.sql("SELECT generation, lease_until FROM claim_lab_job;") == ["1|16"]
        print("Heartbeat am Ablaufzeitpunkt aendert nichts")

        assert claim(b, "A", 16) == ["1|2"]  # gleicher Worker-Name, neuer Versuch
        assert heartbeat(a, 1, 1, 17) == []
        assert obs.sql("SELECT owner, generation, lease_until FROM claim_lab_job;") == ["A|2|26"]
        assert heartbeat(b, 1, 2, 17) == ["27"]
        print("Gleicher Worker-Name genuegt nicht: nur die neue Generation verlaengert")

        assert finish(b, 1, "A", 2, 18) == ["1"]
        assert heartbeat(b, 1, 2, 19) == []
        assert obs.sql("SELECT done, generation, lease_until FROM claim_lab_job;") == ["t|2|27"]
        print("Abgeschlossener Auftrag wird nicht durch Heartbeat reaktiviert")
    finally:
        for s in sessions:
            s.close()


if __name__ == "__main__":
    main()
