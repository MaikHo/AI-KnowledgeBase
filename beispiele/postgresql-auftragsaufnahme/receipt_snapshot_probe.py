import os
import re
import select
import subprocess
import sys
import time

# Nur gegen eine eigens angelegte, leere lokale Labordatenbank verwenden.
if len(sys.argv) != 2 or not re.fullmatch(r"intake_lab_[a-z0-9_]+", sys.argv[1]):
    raise SystemExit("Erwartet: Name einer leeren Labor-DB intake_lab_…")
if os.environ.get("PGHOST") not in {"127.0.0.1", "::1"} or os.environ.get("PGHOSTADDR"):
    raise SystemExit("Erwartet: PGHOST=127.0.0.1 oder ::1, kein PGHOSTADDR")
if os.environ.get("PGSERVICE"):
    raise SystemExit("PGSERVICE darf für dieses Labor nicht gesetzt sein")
if not __debug__:
    raise SystemExit("Nicht mit Python -O starten: Assertions sind die Orakel")
cmd = ['psql', '-XqAt', '-v', 'ON_ERROR_STOP=1', '-d', sys.argv[1]]

def query(sql, env=None):
    return subprocess.check_output(cmd+['-c',sql],env=env,text=True,timeout=10).strip()

def session(name):
    return subprocess.Popen(cmd,env={**os.environ,'PGAPPNAME':name},stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True)

def send(proc, sql):
    proc.stdin.write(sql+'\n'); proc.stdin.flush()

def receive(proc):
    if not select.select([proc.stdout],[],[],10)[0]:
        raise TimeoutError('no statement result')
    value=proc.stdout.readline()
    if not value:
        raise RuntimeError('psql exited without result')
    return value.strip()

cte = "WITH ins AS (INSERT INTO intake VALUES ('alpha','request','B') ON CONFLICT DO NOTHING RETURNING payload) SELECT coalesce((SELECT payload FROM ins),(SELECT payload FROM intake WHERE project='alpha' AND id='request'),'EMPTY');"
query("CREATE TABLE intake (project text, id text, payload text NOT NULL, PRIMARY KEY(project,id))")
for action, expected in [('COMMIT',('EMPTY','A')),('ROLLBACK',('B','B'))]:
    query('TRUNCATE intake')
    a,b=session('kb_a'),session('kb_b')
    try:
        send(a,"BEGIN; INSERT INTO intake VALUES ('alpha','request','A'); SELECT 'A holding';")
        assert receive(a)=='A holding'
        send(b,'BEGIN ISOLATION LEVEL READ COMMITTED; '+cte)
        until=time.monotonic()+8
        while time.monotonic()<until:
            if query("SELECT EXISTS (SELECT FROM pg_stat_activity b JOIN pg_stat_activity a ON a.pid=ANY(pg_blocking_pids(b.pid)) WHERE b.application_name='kb_b' AND a.application_name='kb_a' AND b.wait_event_type='Lock')")=='t':
                break
        else:
            raise TimeoutError('B never observed blocked by A')
        send(a,action+"; SELECT 'A released';")
        assert receive(a)=='A released'
        first=receive(b)
        send(b,"SELECT payload FROM intake WHERE project='alpha' AND id='request';")
        second=receive(b)
        assert (first,second)==expected,(action,first,second)
        send(b,"COMMIT; SELECT 'B committed';")
        assert receive(b)=='B committed'
        assert query('SELECT count(*) FROM intake')=='1'
        print(f'{action}: lock observed, cte={first}, separate_read={second}, rows=1')
    finally:
        for p in (a,b):
            p.stdin.close()
            p.wait(timeout=10)
query("TRUNCATE intake; INSERT INTO intake VALUES ('alpha','request','A'),('other','request','OTHER');")
assert query(cte)=='A'
assert query("SELECT CASE WHEN payload='A' THEN 'Replay' ELSE 'PayloadConflict' END FROM intake WHERE project='alpha' AND id='request'")=='Replay'
assert query("SELECT CASE WHEN payload='B' THEN 'Replay' ELSE 'PayloadConflict' END FROM intake WHERE project='alpha' AND id='request'")=='PayloadConflict'
assert query("SELECT count(*) FROM intake WHERE project='alpha'")=='1'
print('PREEXISTING: cte=A; same test payload=Replay; changed test payload=PayloadConflict; foreign project excluded')
