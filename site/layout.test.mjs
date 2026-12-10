import assert from 'node:assert/strict';
import test from 'node:test';
import { renderPage } from './layout.mjs';

const base = '/AI-KnowledgeBase/';
const fixture = [
  { title: 'Agenten', url: base + 'agentic/', articles: [{ title: 'Workflow', url: base + 'workflow/' }] },
  { title: 'Recherche & Wissen', url: base + 'research/', articles: [{ title: 'Quellen', url: base + 'sources/' }] },
];

const page = (path, kind) => renderPage({
  base, title: 'Test', canonical: 'https://maikho.github.io' + base + path,
  kind, nav: fixture, content: '<p>Beispiel</p>',
});

test('both navigation variants open only the current article topic', () => {
  const html = page('workflow/', 'article');
  assert.equal((html.match(/<details class="topic-group" open>/g) ?? []).length, 2);
  assert.equal((html.match(/<details class="topic-group">/g) ?? []).length, 2);
  assert.equal((html.match(/href="\/AI-KnowledgeBase\/workflow\/" aria-current="page"/g) ?? []).length, 2);
  assert.ok(html.includes('Recherche &amp; Wissen'));
  assert.ok(html.includes('Übersicht: Agenten'));
});

test('category overview stays linked and marked', () => {
  const html = page('research/', 'category');
  assert.equal((html.match(/href="\/AI-KnowledgeBase\/research\/" aria-current="page"/g) ?? []).length, 2);
  assert.equal((html.match(/<details class="topic-group" open>/g) ?? []).length, 2);
});

test('homepage starts with topic disclosures closed and no false current links', () => {
  const html = page('', 'home');
  assert.equal((html.match(/<details class="topic-group">/g) ?? []).length, 4);
  assert.ok(!html.includes('aria-current="page"'));
});
