"""PostgreSQL: getrennte Zeilensperren, Leases und Abschlussgenerationen."""
from intake_probe import Session
from outbox_probe import guard


def claim(session, owner, now):
    assert owner in ("A", "B", "C", "D") and type(now) is int
    return session.sql(f"""
      WITH next_job AS (
        SELECT id FROM claim_lab_job
        WHERE NOT done AND (owner IS NULL OR lease_until <= {now})
        ORDER BY id LIMIT 1 FOR UPDATE SKIP LOCKED
      )
      UPDATE claim_lab_job j
      SET owner = '{owner}', lease_until = {now}+10, generation = generation+1
      FROM next_job n WHERE j.id = n.id
      RETURNING j.id, j.generation;
    """)


def finish(session, job, owner, generation, now):
    assert owner in ("A", "B", "C", "D")
    assert all(type(x) is int for x in (job, generation, now))
    return session.sql(f"""
      UPDATE claim_lab_job SET done=true WHERE id={job} AND owner='{owner}'
      AND generation={generation} AND lease_until>{now} AND NOT done RETURNING id;
    """)


def main():
    guard()
    a, b, obs = sessions = [Session() for _ in range(3)]
    try:
        assert obs.sql("SHOW server_version;")[0].startswith("19.")
        obs.sql("""CREATE TABLE claim_lab_job (
          id int PRIMARY KEY, owner text, generation int NOT NULL DEFAULT 0,
          lease_until int, done bool NOT NULL DEFAULT false);
          INSERT INTO claim_lab_job(id) VALUES (1), (2);""")
        a.sql("BEGIN ISOLATION LEVEL READ COMMITTED; SET LOCAL lock_timeout='2s';")
        assert claim(a, "A", 0) == ["1|1"]
        assert obs.sql("SELECT coalesce(owner, '-') FROM claim_lab_job WHERE id=1;") == ["-"]
        b.sql("BEGIN ISOLATION LEVEL READ COMMITTED; SET LOCAL lock_timeout='2s';")
        assert claim(b, "B", 0) == ["2|1"]
        b.sql("COMMIT;")
        print("Zwei offene Claims: B uebernimmt Auftrag 2 vor Abschluss von A")
        a.sql("ROLLBACK;")
        assert claim(a, "C", 0) == ["1|1"]
        assert finish(b, 2, "B", 1, 1) == ["2"]
        print("Rollback von A: Auftrag 1 kann neu reserviert werden")
        assert claim(b, "D", 9) == []
        assert claim(b, "D", 10) == ["1|2"]
        print("Lease: vor Ablauf kein neuer Claim, am Ablauf neue Generation")
        assert finish(a, 1, "C", 1, 11) == []
        assert finish(b, 1, "D", 2, 11) == ["1"]
        assert obs.sql("SELECT id, owner, generation, done FROM claim_lab_job ORDER BY id;") == [
            "1|D|2|t", "2|B|1|t"]
        print("Alter Abschluss abgewiesen, aktueller Abschluss im Store bestaetigt")
    finally:
        for s in sessions:
            s.close()


if __name__ == "__main__":
    main()
