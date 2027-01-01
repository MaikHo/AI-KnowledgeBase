"""Probe the query and ranking contract independently for each FTS5 profile."""
import sqlite3
import sys
from pathlib import Path
from contextlib import closing

QUERIES = (
    ("word", "alpha"), ("phrase", '"alpha beta"'),
    ("near", "NEAR(alpha beta, 1)"), ("title", "title:alpha"),
    ("and", "alpha AND beta"),
)
ROWS = [(1, "beta filler", "alpha filler"),
        (2, "alpha beta", "alpha alpha filler"),
        (3, "filler", "beta filler")]
lines = []
for stored in (True, False):
    for detail in ("full", "column", "none"):
        with closing(sqlite3.connect(":memory:")) as db:
            suffix = "" if stored else ", content=''"
            db.execute(f"CREATE VIRTUAL TABLE ft USING fts5(title, body, detail={detail}{suffix})")
            db.executemany("INSERT INTO ft(rowid,title,body) VALUES(?,?,?)", ROWS)
            result = []
            for name, query in QUERIES:
                try:
                    ids = db.execute("SELECT rowid FROM ft WHERE ft MATCH ? ORDER BY rowid", (query,)).fetchall()
                    result.append(f"{name}=" + ",".join(str(row[0]) for row in ids))
                except sqlite3.OperationalError as ex:
                    if ex.sqlite_errorcode != sqlite3.SQLITE_ERROR or "not supported" not in str(ex):
                        raise
                    result.append(f"{name}=SQLITE_ERROR")
            aux = db.execute("""SELECT rowid, highlight(ft,1,'[',']'),
                                 snippet(ft,1,'[',']','...',5), bm25(ft)
                                 FROM ft WHERE ft MATCH ? ORDER BY rowid""", ("alpha",)).fetchall()
            assert [r[0] for r in aux] == [1, 2]
            expected_scores = [-1e-6, -1.4915254237288137e-6]
            for i, row in enumerate(aux):
                score = row[3]
                if not stored and detail != "full":
                    assert score == 0
                else:
                    assert abs(score - expected_scores[i]) < 1e-14
            previews = ",".join("NULL" if r[1] is None else r[1] for r in aux)
            snippets = ",".join("NULL" if r[2] is None else r[2] for r in aux)
            result.extend([f"highlight={previews}", f"snippet={snippets}",
                           "bm25=" + ("zero,zero" if all(r[3] == 0 for r in aux) else "negative,distinct")])
            top = db.execute("SELECT rowid FROM ft WHERE ft MATCH ? ORDER BY bm25(ft),rowid LIMIT 1", ("alpha",)).fetchone()
            result.append(f"top1={top[0]}")
            lines.append(("stored" if stored else "contentless") + "/" + detail + " | " + " | ".join(result))
actual = "\n".join(lines) + "\n"
assert actual == Path(__file__).with_name("expected.txt").read_text(encoding="utf-8"), actual
print(actual, end="")
print(f"SQLite {sqlite3.sqlite_version}", file=sys.stderr)
