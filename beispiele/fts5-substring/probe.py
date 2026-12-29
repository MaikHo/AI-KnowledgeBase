"""Reproduce the SQLite FTS5 substring and SQL LIKE contract."""
import sqlite3

with sqlite3.connect(":memory:") as db:
    print("SQLite", sqlite3.sqlite_version)
    db.execute("CREATE VIRTUAL TABLE t USING fts5(body, tokenize='trigram')")
    db.executemany("INSERT INTO t VALUES (?)", [(text,) for text in
        ["code AB_12", "code ABX12", "x😀y", "xy", "Äpfel", "äpfel", "a100%", "a100X"]])
    cases = [
        ("short-match", "body MATCH ?", '"AB"', [], "M0"),
        ("three-match", "body MATCH ?", '"AB_"', [1], "M0"),
        ("wildcard-like", "body LIKE ?", "%AB_12%", [1,2], "L0"),
        ("literal-like", "body LIKE ? ESCAPE '!'", "%AB!_12%", [1], ""),
        ("short-like", "body LIKE ?", "%AB%", [1,2], "L0"),
        ("two-scalars-match", "body MATCH ?", '"😀y"', [], "M0"),
        ("three-scalars-match", "body MATCH ?", '"x😀y"', [3], "M0"),
        ("trigram-case", "body MATCH ?", '"äpf"', [5,6], "M0"),
        ("like-case", "body LIKE ?", "%äpf%", [6], "L0"),
        ("wildcard-percent", "body LIKE ?", "%100%%", [7,8], "L0"),
        ("literal-percent", "body LIKE ? ESCAPE '!'", "%100!%%", [7], ""),
    ]
    for name, predicate, pattern, expected, plan in cases:
        query = "SELECT rowid FROM t WHERE " + predicate
        result = [row[0] for row in db.execute(query + " ORDER BY rowid", (pattern,))]
        detail = db.execute("EXPLAIN QUERY PLAN " + query, (pattern,)).fetchone()[3]
        assert result == expected, (name,result,expected)
        assert detail.endswith("INDEX 0:" + plan), (name, detail)
        print(f"{name}: {','.join(map(str,result)) or '-'} | {plan or 'none'}")
