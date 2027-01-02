"""Count actual SQL effects separately from durable task state."""
from contextlib import closing
from pathlib import Path
import sqlite3
import sys
import tempfile

SCHEMA = """
CREATE TABLE task(id INTEGER PRIMARY KEY, state TEXT NOT NULL);
CREATE TABLE audit(old_state TEXT, new_state TEXT);
INSERT INTO task VALUES(1,'pending');
CREATE TRIGGER task_audit AFTER UPDATE ON task BEGIN
    INSERT INTO audit VALUES(OLD.state,NEW.state);
END;
CREATE VIEW task_view AS SELECT id,state FROM task;
CREATE TRIGGER view_update INSTEAD OF UPDATE ON task_view BEGIN
    UPDATE task SET state=NEW.state WHERE id=OLD.id;
END;
"""
CAS = "UPDATE task SET state='running' WHERE id=1 AND state='pending'"

def scalar(c, sql):
    with closing(c.execute(sql)) as q:
        return q.fetchone()[0]

def snapshot(c):
    return (scalar(c, "SELECT state FROM task WHERE id=1"),
            scalar(c, "SELECT count(*) FROM audit"))

def exec_count(c, sql):
    with closing(c.execute(sql)) as q:
        return q.rowcount

def observed(a, b, label, sql, expected, tx=False):
    base = scalar(a, "SELECT total_changes()")
    count = exec_count(a, sql)
    changes = scalar(a, "SELECT changes()")
    delta = scalar(a, "SELECT total_changes()") - base
    own, other = snapshot(a), snapshot(b)
    result = (count, changes, delta, *own, *other)
    assert result == expected, (label, result, expected)
    print(f"{label} affected={count} changes={changes} total-delta={delta} "
          f"A={own[0]}/{own[1]} B={other[0]}/{other[1]}")
    if tx:
        a.execute("ROLLBACK")
        result = (scalar(a,"SELECT changes()"), scalar(a,"SELECT total_changes()")-base,
                  *snapshot(a), *snapshot(b))
        assert result == (1,2,"pending",0,"pending",0), result
        print("rollback changes=1 total-delta=2 A=pending/0 B=pending/0")

print(f"SQLite {sqlite3.sqlite_version}", file=sys.stderr)
for kind in ("same-value", "guarded-noop", "cas", "rollback", "view", "replay"):
    with tempfile.TemporaryDirectory() as folder:
        path = str(Path(folder)/"test.db")
        with closing(sqlite3.connect(path, isolation_level=None)) as a, closing(sqlite3.connect(path,isolation_level=None)) as b:
            a.executescript(SCHEMA)
            assert snapshot(a) == snapshot(b) == ("pending",0)
            if kind == "same-value":
                observed(a,b,kind,"UPDATE task SET state='pending' WHERE id=1",
                         (1,1,2,"pending",1,"pending",1))
                assert scalar(a,"SELECT old_state=new_state FROM audit")==1
            elif kind == "guarded-noop":
                observed(a,b,kind,"UPDATE task SET state='pending' WHERE id=1 AND state<>'pending'",
                         (0,0,0,"pending",0,"pending",0))
            elif kind == "cas":
                observed(a,b,kind,CAS,(1,1,2,"running",1,"running",1))
            elif kind == "rollback":
                a.execute("BEGIN IMMEDIATE")
                observed(a,b,"before-rollback",CAS,(1,1,2,"running",1,"pending",0),True)
            elif kind == "view":
                observed(a,b,kind,"UPDATE task_view SET state='running' WHERE id=1",
                         (0,0,2,"running",1,"running",1))
            else:
                assert exec_count(a,CAS)==1
                observed(a,b,kind,CAS,(0,0,0,"running",1,"running",1))
