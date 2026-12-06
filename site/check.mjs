import fs from 'node:fs/promises';
import path from 'node:path';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { BASE, ORIGIN,collectArticles } from './content.mjs';
const here = path.dirname(fileURLToPath(import.meta.url));
const dir = path.join(here,'dist');
const docs = await collectArticles(path.resolve(here,'..'));
const sitemap = await fs.readFile(path.join(dir,'sitemap.xml'),'utf8');
assert(!/\/beispiele\/|\/examples\/|AGENTS|BACKLOG/u.test(sitemap));
const imgs=new Set(), descs=new Set();
for (const d of docs.values()) {
  const p = path.join(dir,d.slug,'index.html');
  const html = await fs.readFile(p,'utf8');
  assert.match(html, /<html lang="de"/u);
  assert.equal((html.match(/<h1(?:\s|>)/gu)??[]).length,1,p);
  assert(html.includes('rel="canonical" href="'+ORIGIN+d.url+'"'),p);
  assert(sitemap.includes('<loc>'+ORIGIN+d.url+'</loc>'),d.url);
  const image = html.match(/<meta property="og:image" content="([^"]+)"/u)?.[1];
  const description = html.match(/<meta property="og:description" content="([^"]+)"/u)?.[1];
  assert(description?.length && image===ORIGIN+BASE+d.imagePath,p);
  descs.add(description);
  const png = await fs.readFile(path.join(dir,d.imagePath));
  assert.equal(png.subarray(0,8).toString('hex'),'89504e470d0a1a0a');
  assert.equal(png.readUInt32BE(16),1200);
  assert.equal(png.readUInt32BE(20),627);
  imgs.add(png.toString('base64'));
  for(const [,url] of html.matchAll(/<(?:script|img)\b[^>]*\bsrc="([^"]+)"/gu))
    assert(url.startsWith(BASE), 'Nicht lokales Skript oder Bild: '+url);
  for(const [,url] of html.matchAll(/<link\b[^>]*\bhref="([^"]+)"[^>]*>/gu))
    assert(url.startsWith(BASE)||url===ORIGIN+d.url,'Nicht lokales Stilblatt: '+url);
}
assert.equal(imgs.size,docs.size,'individuelle Vorschaubilder');
for(const slug of ['vibe-coding-agentic-engineering','vibe-coding-agentic-engineering-grundlagen']){
  const html = await fs.readFile(path.join(dir,'wissen','agentic',slug,'index.html'),'utf8');
  assert(html.includes('https://github.com/MaikHo/AI-KnowledgeBase/blob/main/beispiele/csv-abnahme/Program.cs'));
}
assert(descs.size>=2,'individuelle Beschreibungen');
for (const p of ['404.html','index.html','pagefind/pagefind-ui.js','pagefind/pagefind-ui.css','pagefind/pagefind-entry.json','.nojekyll'])
  assert((await fs.stat(path.join(dir,p))).isFile(),p);
for (const p of ['beispiele','examples','wochenberichte','AGENTS.md','BACKLOG.md','CNAME','.git'])
  await assert.rejects(fs.stat(path.join(dir,p)),{code:'ENOENT'});
console.log(docs.size+' Artikel mit Canonical, Open Graph, lokalen PNGs und Seitenpfad geprüft.');
