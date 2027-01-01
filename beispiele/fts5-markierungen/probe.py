"""A controlled FTS5 presentation probe. No real documents or HTML rendering."""
import json
from pathlib import Path
import sqlite3
import sys

cases = json.loads(Path(__file__).with_name("cases.json").read_text(encoding="utf-8"))
db = sqlite3.connect(":memory:")
print(f"Python {sys.version.split()[0]}, SQLite {sqlite3.sqlite_version}", file=sys.stderr)
db.execute("CREATE VIRTUAL TABLE docs USING fts5(body, tokenize='unicode61')")
results = {}
for i, case in enumerate(cases, 1):
    db.execute("INSERT INTO docs(rowid,body) VALUES (?,?)", (i, case["body"]))
    params = {**case, "row": i}
    observed = db.execute("""
        SELECT rowid, body, highlight(docs,0,:start,:end),
               snippet(docs,0,:start,:end,:ellipsis,:tokens)
        FROM docs WHERE rowid=:row AND docs MATCH :query
        """, params).fetchall()
    expected = [(i, case["body"], case["highlight"], case["snippet"])]
    if observed != expected:
        raise AssertionError((case["id"], observed, expected))
    results[case["id"]] = observed[0]
    print(f'{case["id"]}: {observed[0][2]} | {observed[0][3]}')

_, body, h, _ = results["other-marker"]
start, end = cases[2]["start"], cases[2]["end"]
if start in body or end in body:
    raise AssertionError("marker collision")
if h.replace(start, "").replace(end, "") != body or h.count(start) != 1:
    raise AssertionError("incorrect reconstruction")
assert results["literal-marker"][2].count("[[H]]") == 2  # one genuine hit
assert results["truncated"][3] == results["literal-ellipsis"][3]
assert results["truncated"][1] != results["literal-ellipsis"][1]
print("cross-check: literal marker retained, equal snippets from unequal sources")
db.close()
