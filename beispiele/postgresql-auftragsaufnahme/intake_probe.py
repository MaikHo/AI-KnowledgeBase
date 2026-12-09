"""Isolated PostgreSQL intake probe. Requires a disposable server and psql."""
import os
import queue
import subprocess
import threading
import time

BASE = [os.getenv("PSQL", "psql"), "-XAtq", "-v", "ON_ERROR_STOP=1"]
ROLE = "SET ROLE intake_runner;"
MARK = "__intake_done__"


class Session:
    def __init__(self):
        self.p = subprocess.Popen(BASE, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                  stderr=subprocess.STDOUT, text=True, bufsize=1)
        self.out = queue.Queue()
        threading.Thread(target=self.read, daemon=True).start()

    def read(self):
        for line in self.p.stdout:
            self.out.put(line.rstrip("\n"))
        self.out.put(None)

    def send(self, sql):
        self.p.stdin.write(sql + "\n\\echo " + MARK + "\n")
        self.p.stdin.flush()

    def receive(self):
        lines = []
        end = time.monotonic() + 10
        while True:
            line = self.out.get(timeout=max(0.01, end - time.monotonic()))
            if line == MARK:
                return lines
            if line is None:
                raise RuntimeError(f"psql exited: {lines}")
            lines.append(line)

    def sql(self, sql):
        self.send(sql)
        return self.receive()

    def close(self):
        if self.p.poll() is None:
            self.p.stdin.close()
            try:
                self.p.wait(timeout=5)
            except subprocess.TimeoutExpired:
                self.p.kill()
                self.p.wait(timeout=5)


def race(a, b, obs, bpid, key, *, commit, mode, digest):
    assert not a.sql("BEGIN ISOLATION LEVEL READ COMMITTED;")
    original = a.sql(
        f"INSERT INTO task_intake(project_id, operation_key, payload_digest) "
        f"VALUES (1, '{key}', 'original') RETURNING task_id, payload_digest;")
    assert len(original) == 1
    assert not b.sql("BEGIN ISOLATION LEVEL READ COMMITTED;")
    insertion = (
        "INSERT INTO task_intake(project_id, operation_key, payload_digest) "
        f"VALUES (1, '{key}', '{digest}') ON CONFLICT (project_id, operation_key) "
    )
    if mode == "select":
        b.send(insertion + "DO SELECT RETURNING task_id, payload_digest;")
    else:
        b.send("WITH i AS (" + insertion + "DO NOTHING RETURNING task_id, payload_digest) "
               "SELECT task_id, payload_digest FROM i UNION ALL "
               f"SELECT task_id, payload_digest FROM task_intake "
               f"WHERE project_id=1 AND operation_key='{key}' AND NOT EXISTS (SELECT 1 FROM i);")
    end = time.monotonic() + 5
    while obs.sql(f"SELECT cardinality(pg_blocking_pids({bpid}));") != ["1"]:
        if time.monotonic() > end:
            raise TimeoutError("B did not block on A")
        time.sleep(0.01)
    assert not a.sql("COMMIT;" if commit else "ROLLBACK;")
    seen = b.receive()
    fresh = b.sql(f"SELECT task_id, payload_digest FROM task_intake "
                  f"WHERE project_id=1 AND operation_key='{key}';")
    assert not b.sql("COMMIT;")
    assert len(fresh) == 1
    assert obs.sql(f"SELECT count(*) FROM task_intake "
                   f"WHERE project_id=1 AND operation_key='{key}';") == ["1"]
    return original, seen, fresh


def main():
    host = os.getenv("PGHOST", "")
    port = os.getenv("PGPORT", "")
    local = os.path.isabs(host) or (host == "127.0.0.1" and port.isdigit() and int(port) >= 20000)
    if (os.getenv("ALLOW_DISPOSABLE_PG") != "1" or not local
            or os.getenv("PGSERVICE") or os.getenv("PGHOSTADDR")
            or not os.getenv("PGDATABASE", "").startswith("intake_lab")):
        raise RuntimeError("Use an isolated Unix socket or high loopback port and an intake_lab* disposable database")
    a, b, obs = sessions = [Session() for _ in range(3)]
    try:
        version = obs.sql("SHOW server_version;")
        assert version[0].startswith("19."), version
        assert not obs.sql("""
          CREATE ROLE intake_runner;
          CREATE TABLE task_intake (
            task_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
            project_id int NOT NULL,
            operation_key text NOT NULL,
            payload_digest text NOT NULL,
            UNIQUE(project_id, operation_key));
          GRANT SELECT, INSERT ON task_intake TO intake_runner;
        """)
        assert not a.sql(ROLE)
        assert not b.sql(ROLE)
        assert b.sql("SELECT current_user;") == ["intake_runner"]
        bpid = int(b.sql("SELECT pg_backend_pid();")[0])
        x, y, z = race(a, b, obs, bpid, "same", commit=True, mode="select", digest="original")
        assert x == y == z
        print("A-COMMIT + DO SELECT: gleiche ID, eine Zeile")
        x, y, z = race(a, b, obs, bpid, "changed", commit=True, mode="select", digest="abweichend")
        assert x == y == z and y[0].endswith("|original")
        print("A-COMMIT + anderer Digest: original unveraendert, Konflikt erkennbar")
        x, y, z = race(a, b, obs, bpid, "rolled-back", commit=False, mode="select", digest="zweiter")
        assert x != y == z and y[0].endswith("|zweiter")
        print("A-ROLLBACK + DO SELECT: B legt an, eine Zeile")
        x, y, z = race(a, b, obs, bpid, "cte", commit=True, mode="cte", digest="original")
        assert y == [] and x == z
        print("A-COMMIT + DO NOTHING/CTE: keine Zeile, Folge-SELECT findet dieselbe ID")
        print("4/4 Sollfaelle")
    finally:
        for s in [a, b, obs]:
            s.close()


if __name__ == "__main__":
    main()
