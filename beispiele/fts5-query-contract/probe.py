"""Actual bound MATCH, literal phrase vs FTS query syntax; synthetic data only."""
import json
import sqlite3
import sys
from contextlib import closing
from pathlib import Path

HERE = Path(__file__).parent
ROWS = [(1, 'orchid', 'plain'), (2, 'cedar', 'plain'), (3, 'orchid', 'orchid OR cedar'),
        (4, 'plain', 'title orchid'), (5, 'plain', 'orchid'), (6, 'orchard', 'plain'),
        (7, 'ERR-17', 'plain'), (8, 'ERR 17', 'plain'), (9, 'alpha"beta', 'plain'),
        (10, 'alpha beta', 'plain')]
with closing(sqlite3.connect(':memory:')) as db:
    db.execute('CREATE VIRTUAL TABLE ft USING fts5(title, body, tokenize=unicode61)')
    db.executemany('INSERT INTO ft(rowid,title,body) VALUES(?,?,?)', ROWS)
    results = []
    for case in json.loads((HERE / 'cases.json').read_text(encoding='utf-8')):
        value = case['input']
        if case['literal']:
            value = '"' + value.replace('"', '""') + '"'
        try:
            actual = ','.join(str(row[0]) for row in db.execute('SELECT rowid FROM ft WHERE ft MATCH ? ORDER BY rowid', (value,)))
        except sqlite3.OperationalError as ex:
            if ex.sqlite_errorcode != sqlite3.SQLITE_ERROR:
                raise
            actual = 'SQLITE_ERROR'
        results.append(f"{case['name']}: {actual or '<empty>'}")
        assert actual == case['expected'], (case['name'], actual, case['expected'])
    assert db.execute('SELECT count(*) FROM ft').fetchone()[0] == len(ROWS)
    print('\n'.join(results))
    print(f'{len(results)}/{len(results)} passed')
    print(f'SQLite {sqlite3.sqlite_version}', file=sys.stderr)
