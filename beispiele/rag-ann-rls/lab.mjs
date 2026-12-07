import assert from 'node:assert/strict';
import { PGlite } from '@electric-sql/pglite';
import { vector } from '@electric-sql/pglite-pgvector';

const db = await PGlite.create({ extensions: { vector } });
const k = 10;
const queries = Array.from({ length: 12 }, (_, i) =>
  JSON.stringify([Math.sin(i * 2.19), Math.cos(i * 1.83), Math.sin(i * 0.874 + 0.21)]),
);
const modes = {
  exact: "SET enable_seqscan=on; SET enable_indexscan=off; SET enable_bitmapscan=off;",
  hnsw: "SET enable_seqscan=off; SET enable_indexscan=on; SET hnsw.iterative_scan=off;",
  iterative: "SET enable_seqscan=off; SET enable_indexscan=on; SET hnsw.iterative_scan=strict_order;",
};
const search = 'SELECT id FROM documents ORDER BY embedding <-> $1::vector LIMIT 10';

function nodeTypes(node) {
  return [node['Node Type'], ...(node.Plans ?? []).flatMap(nodeTypes)];
}

async function setup() {
  await db.exec(`
    CREATE EXTENSION vector;
    CREATE ROLE scope1 NOLOGIN NOSUPERUSER NOBYPASSRLS;
    CREATE ROLE scope10 NOLOGIN NOSUPERUSER NOBYPASSRLS;
    CREATE ROLE scope50 NOLOGIN NOSUPERUSER NOBYPASSRLS;
    CREATE ROLE scope0 NOLOGIN NOSUPERUSER NOBYPASSRLS;
    CREATE TABLE documents(id int PRIMARY KEY, embedding vector(3) NOT NULL);
    INSERT INTO documents
      SELECT i, ARRAY[sin(i * .12345), cos(i * .91357), sin(i * .73141)]::vector
      FROM generate_series(1,5000) AS g(i);
    CREATE INDEX documents_hnsw ON documents USING hnsw(embedding vector_l2_ops);
    ANALYZE documents;
    GRANT SELECT ON documents TO scope1, scope10, scope50, scope0;
    ALTER TABLE documents ENABLE ROW LEVEL SECURITY;
    CREATE POLICY visible_rows ON documents FOR SELECT
      USING (id % 100 < CASE current_user
        WHEN 'scope1' THEN 1 WHEN 'scope10' THEN 10 WHEN 'scope50' THEN 50 ELSE 0 END);
    SET hnsw.ef_search=40;
    SET hnsw.max_scan_tuples=20000;
  `);
}

async function measure(scope) {
  await db.exec(`SET ROLE scope${scope}`);
  const { rows: [{ visible }] } = await db.query('SELECT count(*)::int AS visible FROM documents');
  assert.equal(visible, scope * 50, 'RLS-Sicht stimmt nicht');
  const results = new Map(queries.map(q => [q, {}]));
  const plans = {};
  for (const [mode, settings] of Object.entries(modes)) {
    await db.exec(settings);
    const plan = (await db.query('EXPLAIN (FORMAT JSON) ' + search, [queries[0]])).rows[0]['QUERY PLAN'][0].Plan;
    plans[mode] = nodeTypes(plan);
    if (mode === 'exact') assert.ok(plans[mode].includes('Seq Scan'), plans[mode].join(', '));
    else {
      assert.equal(plan.Plans?.[0]?.['Index Name'], 'documents_hnsw', 'kein HNSW-Plan');
    }
    for (const q of queries) {
      const ids = (await db.query(search, [q])).rows.map(x => x.id);
      results.get(q)[mode] = ids;
    }
  }
  let exactCount = 0;
  const stats = Object.fromEntries(['hnsw', 'iterative'].map(x =>
    [x, { Treffer: 0, RecallSumme: 0, Unterfuellt: 0, Unzulaessig: 0 }],
  ));
  for (const outcomes of results.values()) {
    const reference = new Set(outcomes.exact);
    assert.equal(reference.size, k);
    assert.ok([...reference].every(id => id % 100 < scope));
    exactCount += reference.size;
    for (const [mode, totals] of Object.entries(stats)) {
      const ids = outcomes[mode];
      assert.equal(ids.length, new Set(ids).size);
      totals.Treffer += ids.length;
      totals.RecallSumme += ids.filter(id => reference.has(id)).length;
      totals.Unterfuellt += Number(ids.length < k);
      totals.Unzulaessig += ids.filter(id => id % 100 >= scope).length;
    }
  }
  for (const totals of Object.values(stats)) {
    assert.equal(totals.Unzulaessig, 0);
    totals.RecallAt10 = totals.RecallSumme / exactCount;
    delete totals.RecallSumme;
  }
  await db.exec('RESET ROLE');
  return { scope, sichtbareZeilen: visible, exakteTreffer: exactCount, plans, ...stats };
}

try {
  await setup();
  const version = (await db.query(
    "SELECT current_setting('server_version') AS pg, extversion AS vector FROM pg_extension WHERE extname='vector'",
  )).rows[0];
  const result = [];
  for (const percent of [1, 10, 50]) result.push(await measure(percent));
  await db.exec('SET ROLE scope0');
  assert.equal((await db.query(search, [queries[0]])).rows.length, 0);
  await db.exec('RESET ROLE');

  // Negativkontrolle: ab hier ausschließlich synthetische Daten und Rollen.
  await db.exec('BEGIN; ALTER TABLE documents DISABLE ROW LEVEL SECURITY; SET ROLE scope0');
  const forcedFalse = (await db.query(search, [queries[0]])).rows.length;
  assert.equal(forcedFalse, k, 'Negativkontrolle muss unzulässige Treffer zeigen');
  await db.exec('ROLLBACK');
  await db.exec('SET ROLE scope0');
  assert.equal((await db.query(search, [queries[0]])).rows.length, 0);
  await db.exec('RESET ROLE');
  console.log(JSON.stringify({ version, queries: queries.length, k, result, Negativkontrolle: forcedFalse }, null, 2));
} finally {
  await db.close();
}
