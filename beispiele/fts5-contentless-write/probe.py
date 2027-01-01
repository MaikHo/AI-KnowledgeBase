"""Shared SQL contract on a fresh synthetic SQLite database for every case."""
import json
import sqlite3
import sys
from contextlib import closing
from pathlib import Path

root = Path(__file__).parent
spec = json.loads((root / "queries.json").read_text(encoding="utf-8"))
lines = []
for profile, options in spec["profiles"]:
    for name, operation in spec["cases"]:
        with closing(sqlite3.connect(":memory:")) as db:
            db.execute(f"CREATE VIRTUAL TABLE ft USING fts5(title, body, {options})")
            db.execute("INSERT INTO ft(rowid,title,body) VALUES(1,'orchid','violet')")
            db.commit()
            try:
                db.execute(operation)
                db.commit()
                status = "OK"
            except sqlite3.Error as error:
                status = f"ERROR:{error.sqlite_errorcode}"
                db.rollback()
            terms = []
            for term in spec["terms"]:
                rows = db.execute(
                    "SELECT rowid, title, body FROM ft WHERE ft MATCH ? ORDER BY rowid",
                    (term,),
                ).fetchall()
                values = ";".join(",".join("NULL" if v is None else str(v) for v in row) for row in rows)
                terms.append(f"{term}:{values}")
            if name == "secure-delete-config":
                row = db.execute("SELECT v FROM ft_config WHERE k='secure-delete'").fetchone()
                terms.append(f"config:{row[0] if row else 'absent'}")
            lines.append(f"{profile}/{name}={status}|" + "|".join(terms))
actual = "\n".join(lines) + "\n"
assert actual == (root / "expected.txt").read_text(encoding="utf-8"), actual
print(actual, end="")
print(f"SQLite {sqlite3.sqlite_version}", file=sys.stderr)
