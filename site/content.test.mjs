import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { parseArticle, collectArticles, renderArticle, makeNav } from './content.mjs';

const fixture = (body, extra='') => '---\ntitle: "Ein Test"\nkind: guide\nupdated: 2026-12-06\ntags: [test]\n'+extra+'---\n# Ein Test\n\n'+body+'\n';
async function tree(fn) {
  const d=await fs.mkdtemp(path.join(os.tmpdir(),'kb-site-'));
  try {
    await fs.mkdir(path.join(d,'wissen','agentic','media'),{recursive:true});
    await fs.mkdir(path.join(d,'beispiele'),{recursive:true});
    const save=async(p,x)=>fs.writeFile(path.join(d,p),x);
    await fn(d,save);
  } finally { await fs.rm(d,{recursive:true,force:true}); }
}
test('Frontmatter: Datum validieren und Unicode als Heading-ID erhalten',()=>{
  const x = parseArticle(fixture('## Prüfung und Größe\n\n## Prüfung und Größe'), 'test');
  assert.equal(x.updated,'2026-12-06');
  assert.deepEqual(x.toc.map(t=>t.id),['prüfung-und-größe','prüfung-und-größe-1']);
  assert.throws(()=>parseArticle(fixture('Text').replace('2026-12-06','2026-02-31'),'test'),/Aktualisierungsdatum/);
});
test('Artikel ohne führende Einzel-H1 und ungültige Metadaten ablehnen',()=>{
  assert.throws(()=>parseArticle(fixture('# Zweite H1'),'test'),/führende H1/);
  assert.throws(()=>parseArticle(fixture('Text').replace('kind: guide','kind: draft'),'test'),/Artikelmetadaten/);
});
test('Root-relative Site-Links, Fragmente und GitHub-Beispielquellen',()=>tree(async(d,save)=>{
  await save('wissen/agentic/start.md',fixture('[Abschnitt](zweiter.md#prüfung) und [Beispiel](../../beispiele/code.cs).'));
  await save('wissen/agentic/zweiter.md',fixture('## Prüfung'));
  await save('beispiele/code.cs','example');
  const docs=await collectArticles(d);
  const x=await renderArticle(d,docs.get('wissen/agentic/start.md'),docs,new Map());
  assert.match(x,/\/AI-KnowledgeBase\/wissen\/agentic\/zweiter\/#%C3%BC|\/AI-KnowledgeBase\/wissen\/agentic\/zweiter\/#pr%C3%BCfung|\/AI-KnowledgeBase\/wissen\/agentic\/zweiter\/#prüfung/u);
  assert.match(x,/https:\/\/github\.com\/MaikHo\/AI-KnowledgeBase\/blob\/main\/beispiele\/code\.cs/u);
  assert.equal(docs.size,2);
}));
test('Fehlerhafte Sprungmarke verhindert einen Build',()=>tree(async(d,save)=>{
  await save('wissen/agentic/start.md',fixture('[Abschnitt](#gibt-es-nicht)'));
  const docs=await collectArticles(d);
  await assert.rejects(renderArticle(d,docs.values().next().value,docs,new Map()),/Sprungmarke nicht vorhanden/);
}));
test('Nur lokale, referenzierte Bilder aus explizitem Medienpfad',()=>tree(async(d,save)=>{
  await save('wissen/agentic/media/x.png','fixture');
  await save('wissen/agentic/start.md',fixture('![Probe](media/x.png)'));
  let docs=await collectArticles(d); const assets=new Map();
  const x=await renderArticle(d,docs.values().next().value,docs,assets);
  assert.match(x,/\/AI-KnowledgeBase\/assets\/media\/wissen\/agentic\/media\/x.png/);
  assert.equal(assets.size,1);
  await save('wissen/agentic/start.md',fixture('![Remote](https://example.org/x.png)'));
  docs=await collectArticles(d);
  await assert.rejects(renderArticle(d,docs.values().next().value,docs,new Map()),/Externes Bild/);
}));
test('Inhalte als Daten rendern, Syntaxhighlight und Mermaid-Quelle',()=>tree(async(d,save)=>{
  await save('wissen/agentic/start.md',fixture([
    '<div>harmloser Testtext</div>','','```csharp','var text = "<b>";','```','','```mermaid','flowchart LR','  A[Markdown] --> B[HTML]','```'
  ].join('\n')));
  const docs=await collectArticles(d), doc=docs.values().next().value;
  const x=await renderArticle(d,doc,docs,new Map());
  assert.equal(doc.hasMermaid,true);
  assert.match(x,/&lt;div&gt;harmloser Testtext/u);
  assert.match(x,/hljs language-csharp/u);
  assert.match(x,/class="mermaid"[^>]+>flowchart LR/u);
}));

test('HTTP-Werkzeugordner, README und relative Artikel-Links',()=>tree(async(d,save)=>{
  await fs.mkdir(path.join(d,'wissen','http','bruno'),{recursive:true});
  await save('wissen/http/bruno/README.md',fixture('[Bedienung](benutzung.md)'));
  await save('wissen/http/bruno/benutzung.md',fixture('[Übersicht](README.md)'));
  let docs=await collectArticles(d);
  assert.equal(docs.get('wissen/http/bruno/README.md').url,'/AI-KnowledgeBase/wissen/http/bruno/');
  assert.match(await renderArticle(d,docs.get('wissen/http/bruno/benutzung.md'),docs,new Map()),
    /href="\/AI-KnowledgeBase\/wissen\/http\/bruno\/"/u);
  await save('wissen/http/bruno.md',fixture('Nicht eindeutiger Pfad'));
  await assert.rejects(collectArticles(d),/Doppelte öffentliche Artikelpfade/);
}));

test('Symlinks im HTTP-Werkzeugordner werden abgewiesen',()=>tree(async(d,save)=>{
  await fs.mkdir(path.join(d,'wissen','http','bruno'),{recursive:true});
  await save('beispiele/extern.md',fixture('Nicht Teil der Site'));
  await fs.symlink(path.join(d,'beispiele','extern.md'),path.join(d,'wissen','http','bruno','README.md'));
  await assert.rejects(collectArticles(d),/Symbolischer Link/);
}));


test('OpenCode erscheint als eigene Rubrik, alte Artikelpfade bleiben erhalten',()=>tree(async(d,save)=>{
  await fs.mkdir(path.join(d,'wissen','opencode'));
  await save('wissen/agentic/opencode-alt.md',fixture('Bestehender Artikel.'));
  await save('wissen/opencode/einstieg.md',fixture('[Bestehender Artikel](../agentic/opencode-alt.md).'));
  const docs=await collectArticles(d);
  const topic=makeNav(docs).find(x=>x.id==='opencode');
  assert.equal(topic.title,'OpenCode');
  assert.equal(topic.url,'/AI-KnowledgeBase/wissen/opencode/');
  assert.deepEqual(topic.articles.map(x=>x.source),['wissen/opencode/einstieg.md']);
  assert.equal(docs.get('wissen/agentic/opencode-alt.md').url,'/AI-KnowledgeBase/wissen/agentic/opencode-alt/');
}));
