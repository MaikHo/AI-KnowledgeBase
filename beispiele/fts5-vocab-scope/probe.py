"""Run the same seven SQL queries against three synthetic FTS5 detail profiles."""
import json
import sqlite3
import sys
from contextlib import closing
from pathlib import Path

ROOT = Path(__file__).parent
SPEC = json.loads((ROOT / 'queries.json').read_text(encoding='utf-8'))
lines = []
for detail in ('full', 'column', 'none'):
    with closing(sqlite3.connect(':memory:')) as db:
        for statement in SPEC['schema']:
            db.execute(statement.replace('{detail}', detail))
        for name, query in SPEC['queries']:
            rows = db.execute(query).fetchall()
            output = ';'.join(','.join('NULL' if value is None else str(value) for value in row) for row in rows)
            lines.append(f'{detail}/{name}={output}')
actual = '\n'.join(lines) + '\n'
assert actual == (ROOT / 'expected.txt').read_text(encoding='utf-8'), actual
print(actual, end='')
print(f'SQLite {sqlite3.sqlite_version}', file=sys.stderr)
