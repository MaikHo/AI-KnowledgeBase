import fs from 'node:fs/promises';
import path from 'node:path';
import MarkdownIt from 'markdown-it';
import GitHubSlugger from 'github-slugger';
import { parse as yaml } from 'yaml';
import hljs from 'highlight.js';
import { groupArticles } from './topic-groups.mjs';

export const BASE = '/AI-KnowledgeBase/';
export const ORIGIN = 'https://maikho.github.io';
export const GITHUB = 'https://github.com/MaikHo/AI-KnowledgeBase';
export const esc = (x) => String(x).replace(/[&<>"']/g, (c) =>
  ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'})[c]);
export const publicUrl = (p) => new URL(p, ORIGIN).href;
const categories = new Map([
  ['agentic', ['Agentic Engineering', 'Agenten, Tool-Verträge, Orchestrierung und überprüfbare Workflows.']],
  ['dotnet', ['C# & .NET', 'Lokale Inferenz, Machine Learning und Architektur in .NET.']],
  ['lokal', ['Lokale Modelle', 'Ollama, LM Studio, Open WebUI und Modellprofile.']],
  ['opencode', ['OpenCode', 'Einrichtung, Projektregeln, Code Mode und belegte Arbeitsabläufe aus dem OpenCodeBuch.']],
  ['mcp', ['Model Context Protocol', 'Protokoll, Tool-Verträge und Integration.']],
  ['skills', ['Agent Skills', 'Wiederverwendbare Anleitungen, Auswahl, Sicherheitsprüfung und kontrollierte Freigabe.']],
  ['rag', ['RAG & Gedächtnis', 'Retrieval, Berechtigungen und persistenter Arbeitskontext.']],
  ['http', ['API- und HTTP-Diagnose', 'Anfragen reproduzieren, Streams prüfen und eigene Clients im Labor beobachten.']]
]);
const media = new Set(['.png', '.jpeg', '.jpg', '.webp', '.avif', '.gif']);
const cleanArticle = /^[a-z0-9]+(?:-[a-z0-9]+)*\.md$/u;
const cleanTopic = /^[a-z0-9]+(?:-[a-z0-9]+)*$/u;
const sourceUrl = (rel) => GITHUB + '/blob/main/' + rel.split('/').map(encodeURIComponent).join('/');
const md = new MarkdownIt({ html: false, linkify: false, typographer: false });
const textInline = (t) => (t.children ?? []).map((c) =>
  ['text', 'code_inline', 'image'].includes(c.type) ? c.content :
    ['softbreak', 'hardbreak'].includes(c.type) ? ' ' : '').join('');
const filesFrom = async (dir) => (await fs.readdir(dir, {withFileTypes:true}))
  .sort((a,b) => a.name < b.name ? -1 : a.name === b.name ? 0 : 1);

function checkDate(v, source) {
  if (v == null) return null;
  if (typeof v !== 'string' || !/^\d{4}-\d{2}-\d{2}$/u.test(v) ||
    Number.isNaN(Date.parse(v)) || new Date(v).toISOString().slice(0,10) !== v) {
    throw new Error('Ungültiges Aktualisierungsdatum: ' + source);
  }
  return v;
}

export function parseArticle(raw, rel) {
  const match = raw.match(/^\uFEFF?---\r?\n([\s\S]*?)\r?\n---[ \t]*\r?\n/u);
  if (!match) throw new Error('Frontmatter fehlt: ' + rel);
  const meta = yaml(match[1], {schema:'core', maxAliasCount:0});
  if (!meta || typeof meta.title !== 'string' || !meta.title.trim() ||
    !['guide','release'].includes(meta.kind) || !Array.isArray(meta.tags) ||
    meta.tags.some((v) => typeof v !== 'string' || !v.trim())) {
    throw new Error('Ungültige Artikelmetadaten: ' + rel);
  }
  const tokens = md.parse(raw.slice(match[0].length), {});
  const slugger = new GitHubSlugger();
  const toc = [], anchors = new Set();
  let title = '', headingId = '';
  for (let i=0; i<tokens.length; i++) {
    const t = tokens[i];
    if (t.type !== 'heading_open') continue;
    const label = textInline(tokens[i+1]).trim();
    if (!label) throw new Error('Leere Überschrift: ' + rel);
    const id = slugger.slug(label);
    anchors.add(id);
    t.attrSet('id',id);
    const level = Number(t.tag.slice(1));
    if (level === 1) {
      if (title || i !== 0) throw new Error('Eine führende H1 erwartet: ' + rel);
      title = label; headingId = id;
    } else toc.push({title:label,id,level});
  }
  if (!title) throw new Error('H1 fehlt: ' + rel);
  const intro = tokens[tokens.findIndex((t) => t.type === 'paragraph_open')+1];
  const description = (typeof meta.description === 'string' && meta.description.trim()) ||
    (intro?.type === 'inline' ? textInline(intro).trim().replace(/\s+/gu,' ').slice(0,165) : meta.title);
  const hasMermaid = tokens.some((t) => t.type === 'fence' && t.info.trim().split(/\s+/u)[0] === 'mermaid');
  return {title,headingId,metaTitle:meta.title,description,toc,anchors,updated:checkDate(meta.updated, rel),
    tags:[...new Set(meta.tags)],tokens:tokens.slice(3),hasMermaid,kind:'article'};
}

md.renderer.rules.fence = (tokens, idx) => {
  const {content,info} = tokens[idx];
  const lang = info.trim().split(/\s+/u)[0];
  const language = /^[a-z0-9_+-]{1,24}$/iu.test(lang) ? lang : '';
  if (language === 'mermaid') return '<pre class="mermaid" aria-label="Mermaid-Diagramm; bei deaktiviertem JavaScript als Text">' + esc(content) + '</pre>\n';
  const markup = language && hljs.getLanguage(language)
    ? hljs.highlight(content, {language, ignoreIllegals:true}).value : esc(content);
  return '<pre><code' + (language ? ' class="hljs language-'+esc(language)+'"' : '') + '>'+markup+'</code></pre>\n';
};

const toPosix = (p) => p.split(path.sep).join('/');
const relOf = (root, p) => {
  const rel = path.relative(root,p);
  if (!rel || rel === '..' || rel.startsWith('..'+path.sep) || path.isAbsolute(rel)) {
    throw new Error('Pfad verlässt den Inhaltsbereich');
  }
  return toPosix(rel);
};
const decode = (p) => {
  try { return decodeURIComponent(p); } catch { throw new Error('Ungültige URL-Kodierung'); }
};
const segments = (p) => p.split('/').map(encodeURIComponent).join('/');
async function ordinaryFile(file) {
  const s = await fs.lstat(file);
  return s.isFile() && await fs.realpath(file) === file;
}

export async function collectArticles(root) {
  root = await fs.realpath(root);
  const docs = new Map();
  const dir = path.join(root,'wissen');
  if (await fs.realpath(dir) !== dir) throw new Error('Inhaltsverzeichnis ist ein symbolischer Link');
  async function addArticle(cat, item, folder) {
    if (item.isSymbolicLink()) throw new Error('Symbolischer Link im Themenordner: '+item.name);
    if (!item.isFile() || !item.name.endsWith('.md')) return;
    const overview = folder && item.name === 'README.md';
    if (!overview && (!cleanArticle.test(item.name) || item.name === 'index.md')) {
      throw new Error('Unzulässiger Artikelpfad: '+item.name);
    }
    const prefix = 'wissen/'+cat+(folder ? '/'+folder : '');
    const rel = prefix+'/'+item.name;
    const slug = overview ? prefix : rel.slice(0,-3);
    const parsed = parseArticle(await fs.readFile(path.join(root,rel),'utf8'),rel);
    docs.set(rel, {...parsed,source:rel,slug,url:BASE+slug+'/',sourceUrl:sourceUrl(rel),
      categoryId:cat,category:categories.get(cat)?.[0] ?? cat, imagePath:'assets/social/'+slug+'.png'});
  }
  for (const cat of await filesFrom(dir)) {
    if (cat.isSymbolicLink()) throw new Error('Symbolischer Link unter wissen/: '+cat.name);
    if (!cat.isDirectory()) continue;
    if (!cleanTopic.test(cat.name)) throw new Error('Ungültiger Themenpfad: '+cat.name);
    const topic = path.join(dir,cat.name);
    for (const item of await filesFrom(topic)) {
      if (cat.name === 'http' && item.isDirectory()) {
        if (!cleanTopic.test(item.name)) throw new Error('Ungültiger Werkzeugpfad: '+item.name);
        for (const child of await filesFrom(path.join(topic,item.name))) {
          if (child.isDirectory()) throw new Error('Nicht unterstützte Verschachtelung: '+child.name);
          await addArticle(cat.name,child,item.name);
        }
      } else {
        await addArticle(cat.name,item);
      }
    }
  }
  const slugs = new Set([...docs.values()].map(article => article.slug));
  if (slugs.size !== docs.size) throw new Error('Doppelte öffentliche Artikelpfade');
  if (!docs.size) throw new Error('Keine Wissensartikel gefunden');
  return docs;
}

export async function renderArticle(root, doc, docs, assets) {
  root = await fs.realpath(root);
  async function resolve(raw, image) {
    if (!raw) throw new Error('Leere Referenz');
    if (/^(?:https?:|mailto:)/iu.test(raw) || raw.startsWith('//')) {
      if (image) throw new Error('Externes Bild ist nicht erlaubt');
      return raw;
    }
    if (/^[a-z][a-z\d+.-]*:/iu.test(raw)) throw new Error('Nicht erlaubtes Protokoll');
    const [, pathname, query='', hash=''] = raw.match(/^([^?#]*)(\?[^#]*)?(#.*)?$/u) ?? [];
    const filename = pathname ? path.resolve(path.dirname(path.join(root,doc.source)),decode(pathname)) : path.join(root,doc.source);
    const rel = relOf(root, filename);
    if (image) {
      if (!/^wissen\/[a-z\d-]+\/(?:assets|media)\//u.test(rel) || !media.has(path.extname(rel).toLowerCase()) ||
          !await ordinaryFile(filename)) throw new Error('Bild liegt nicht im lokalen Medienbereich oder fehlt');
      const target = 'assets/media/'+rel;
      assets.set(target,filename);
      return BASE+segments(target)+query+hash;
    }
    const article=docs.get(rel);
    if (article) {
      if (hash && !article.anchors.has(decode(hash.slice(1)))) {
        throw new Error('Sprungmarke nicht vorhanden: '+raw);
      }
      return (pathname ? article.url : '')+query+hash;
    }
    if (!await ordinaryFile(filename)) throw new Error('Linkziel fehlt oder ist nicht erlaubt: '+raw);
    if (!/^(?:beispiele\/|examples\/|wochenberichte\/|LICENSE$|README\.md$|BACKLOG\.md$|AGENTS\.md$)/u.test(rel)) {
      throw new Error('Nicht veröffentlichtes Linkziel außerhalb der Freigabeliste: '+rel);
    }
    return sourceUrl(rel)+query+hash;
  }
  async function walk(tokens) {
    for (const t of tokens) {
      try {
        if (t.type === 'link_open') t.attrSet('href',await resolve(t.attrGet('href'),false));
        if (t.type === 'image') t.attrSet('src',await resolve(t.attrGet('src'),true));
      } catch (e) { throw new Error(doc.source+': '+e.message); }
      if (t.children) await walk(t.children);
    }
  }
  await walk(doc.tokens);
  return md.renderer.render(doc.tokens,md.options,{});
}
export function makeNav(docs) {
  const nav = new Map();
  for (const doc of docs.values()) {
    if (!nav.has(doc.categoryId)) nav.set(doc.categoryId, {
      id:doc.categoryId,title:doc.category,url:BASE+'wissen/'+doc.categoryId+'/',
      description:categories.get(doc.categoryId)?.[1] ?? 'Technische Artikel und praktische Beispiele.',
      articles:[]
    });
    nav.get(doc.categoryId).articles.push(doc);
  }
  return [...nav.values()].map((category) => ({...category, groups:groupArticles(category.id, category.articles)}));
}
