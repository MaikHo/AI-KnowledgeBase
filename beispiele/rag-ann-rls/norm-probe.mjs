import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { PGlite } from '@electric-sql/pglite';
import { vector } from '@electric-sql/pglite-pgvector';

const cases = JSON.parse(await readFile(new URL('./norm-cases.json', import.meta.url), 'utf8'));
const db = await PGlite.create({ extensions: { vector } });
try {
  await db.exec('CREATE EXTENSION vector');
  const version = (await db.query("SELECT current_setting('server_version') AS pg, extversion AS vector FROM pg_extension WHERE extname='vector'")).rows[0];
  assert.deepEqual(version, { pg: '19.0', vector: '0.8.7' });
  console.log(`PostgreSQL ${version.pg}; pgvector ${version.vector} (PGlite/WASM)`);
  for (const c of cases) {
    const row = (await db.query(
      'SELECT vector_norm($1::vector)::text AS norm, ($1::vector <=> $2::vector)::text AS distance, (l2_normalize($1::vector) <=> l2_normalize($2::vector))::text AS normalized',
      [JSON.stringify(c.a), JSON.stringify(c.b)]
    )).rows[0];
    const norm = Number(row.norm);
    assert.ok(Number.isFinite(norm) && norm >= 0);
    const kind = norm > 0 ? 'positive' : 'zero';
    assert.deepEqual([kind, row.distance, row.normalized], [c.norm, c.sql, c.normalized], c.id);
    console.log(`${c.id} norm=${kind} raw=${row.distance} normalized=${row.normalized}`);
  }
} finally {
  await db.close();
}
