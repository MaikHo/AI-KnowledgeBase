import fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import * as pagefind from 'pagefind';
import { BASE, esc, publicUrl, collectArticles, renderArticle, makeNav } from './content.mjs';
import { renderPage } from './layout.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here,'..');
const out = path.join(here,'dist');
const stage = await fs.mkdtemp(path.join(here,'.stage-'));
async function save(p, data) {
  const dst = path.join(stage,p);
  await fs.mkdir(path.dirname(dst),{recursive:true});
  await fs.writeFile(dst,data);
}
async function copy(src,p) { await save(p, await fs.readFile(src)); }
const refs = new Map([
  ['wissen/agentic/vibe-coding-agentic-engineering.md','Ein CSV-Beispiel und ein Architekturfall zeigen, woran sich mehr als eine grüne Demo messen lässt.'],
  ['wissen/agentic/vibe-coding-agentic-engineering-grundlagen.md','Werkzeuge, Datenfluss und überprüfbare Grenzen für Coding-Agenten, mit reproduzierbarem C#-Labor.']
]);
const newFirst=(a,b)=> (a.updated ?? '') < (b.updated ?? '') ? 1 :
  (a.updated ?? '') > (b.updated ?? '') ? -1 : a.url < b.url ? -1 : Number(a.url !== b.url);
const cardLink = (d) => '<li><a href="'+esc(d.url)+'"><strong>'+esc(d.title)+'</strong></a><p>'+esc(d.description)+'</p></li>';
try {
  const docs = await collectArticles(root);
  const nav = makeNav(docs);
  const assets = new Map();
  const pages = [];
  const page = (file, d) => {
    pages.push({url:d.url,updated:d.updated,kind:d.kind});
    return save(file, renderPage({base:BASE,nav,tags:[],toc:[],canonical:publicUrl(d.url),...d}));
  };
  const top = [...docs.values()].sort(newFirst);
  const categoryCards = nav.map((m)=>'<li><a href="'+esc(m.url)+'"><strong>'+esc(m.title)+'</strong></a><p>'+
    esc(m.description)+'</p><small>'+m.articles.length+' Artikel'+'</small></li>').join('');
  const curated = top.filter((d)=>refs.has(d.source));
  const cardDir = 'assets/social';
  const siteCard = cardDir+'/index.png';
  await page('index.html',{
    kind:'home',title:'Technisches Wissen, das sich überprüfen lässt.',url:BASE,
    description:'Eine öffentliche Wissensbasis für Agentic AI Engineering, lokale Modelle und .NET. Mit Quellen und reproduzierbaren Beispielen.',
    ogImage:publicUrl(BASE+siteCard),
    content:'<section aria-labelledby="themen"><h2 id="themen">Themenbibliothek</h2><ul class="topic-grid">'+categoryCards+
      '</ul></section><section aria-labelledby="direkt"><h2 id="direkt">Direkt einsteigen</h2><ul class="article-list">'+
      curated.map(cardLink).join('')+'</ul></section><section aria-labelledby="neu"><h2 id="neu">Zuletzt aktualisiert</h2><ul class="article-list">'+
      top.slice(0,5).map(cardLink).join('')+'</ul></section>'
  });
  const cards=[{title:'AI-KnowledgeBase',category:'Technisches Handbuch',path:siteCard}];
  for (const cat of nav) {
    await page('wissen/'+cat.id+'/index.html',{
      ...cat, kind:'category', category:cat.title, ogImage:publicUrl(BASE+siteCard),
      content:(cat.groups.length ? cat.groups : [{title:'Artikel',articles:cat.articles}]).map(group =>
        '<section><h2>'+esc(group.title)+'</h2><ul class="article-list">'+group.articles.map(cardLink).join('')+'</ul></section>').join('')
    });
  }
  for(const doc of docs.values()){
    const content=await renderArticle(root,doc,docs,assets);
    const description=refs.get(doc.source) ?? doc.description;
    await page(doc.slug+'/index.html',{
      ...doc,content,description,ogImage:publicUrl(BASE+doc.imagePath)
    });
    cards.push({title:doc.title,category:doc.category,path:doc.imagePath});
  }
  await save('404.html',renderPage({
    kind:'not-found',base:BASE, nav,tags:[],toc:[],title:'Diese Seite gibt es nicht.',
    description:'Die gesuchte Seite wurde nicht gefunden.',
    content:'<p><a href="'+BASE+'">Zur Themenbibliothek</a></p>'
  }));
  for (const [p,src] of assets) await copy(src,p);
  for (const p of ['site.js','site.css']) await copy(path.join(here,'assets',p),'assets/'+p);
  await copy(path.join(here,'node_modules','mermaid','dist','mermaid.min.js'),'assets/mermaid.min.js');
  for (const dep of ['mermaid','highlight.js'])
    await copy(path.join(here,'node_modules',dep,'LICENSE'),'assets/lizenzen/'+dep+'.txt');
  await copy(path.join(here,'node_modules','mermaid','THIRD_PARTY_NOTICES'),'assets/lizenzen/mermaid-drittanbieter.txt');
  for (const name of (await fs.readdir(path.join(here,'node_modules','pagefind','LICENSE'))).sort())
    await copy(path.join(here,'node_modules','pagefind','LICENSE',name),'assets/lizenzen/pagefind/'+name);
  const xml = pages.map((p)=>'<url><loc>'+esc(publicUrl(p.url))+'</loc>'+
    (p.updated?'<lastmod>'+esc(p.updated)+'</lastmod>':'')+'</url>').join('\n');
  await save('sitemap.xml','<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n'+xml+'\n</urlset>\n');
  await save('.nojekyll','');
  await save('.cards.json',JSON.stringify(cards));
  const child=spawnSync(process.env.PYTHON || 'python3',[
    path.join(here,'social.py'),path.join(stage,'.cards.json'),stage
  ],{stdio:'inherit'});
  if(child.error || child.status !== 0) throw child.error ?? new Error('Social-Card-Build fehlgeschlagen');
  await fs.rm(path.join(stage,'.cards.json'));
  const made=await pagefind.createIndex({forceLanguage:'de'});
  if (made.errors.length) throw new Error(made.errors.join('; '));
  try {
    const read=await made.index.addDirectory({path:stage});
    if(read.errors.length || !read.page_count) {
      throw new Error('Suchindex ohne brauchbaren Inhalt: '+read.errors.join('; '));
    }
    const write=await made.index.writeFiles({outputPath:path.join(stage,'pagefind')});
    if(write.errors.length) throw new Error(write.errors.join('; '));
  } finally { await made.index.deleteIndex(); }
  await fs.rm(out,{recursive:true,force:true});
  await fs.rename(stage,out);
  console.log(docs.size+' Artikel, '+nav.length+' Themen und '+cards.length+' Vorschaukarten gebaut.');
} catch(e) {
  await fs.rm(stage,{recursive:true,force:true});
  throw e;
} finally { await pagefind.close(); }
