const repository = 'https://github.com/MaikHo/AI-KnowledgeBase';
const escape = (value) => String(value ?? '').replace(/[&<>"']/g, (char) =>
  ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[char]);

function navLink(url, label, active) {
  return `<a href="${escape(url)}"${active ? ' aria-current="page"' : ''}>${escape(label)}</a>`;
}

function dateLabel(value) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value ?? '')) return '';
  const date = new Date(`${value}T00:00:00Z`);
  if (Number.isNaN(date.valueOf()) || date.toISOString().slice(0, 10) !== value) return '';
  return `Aktualisiert am <time datetime="${escape(value)}">${new Intl.DateTimeFormat('de-DE', {
    dateStyle: 'medium', timeZone: 'UTC',
  }).format(date)}</time>`;
}

export function renderPage(d) {
  const { base, title, description, canonical, ogImage, kind, content, category, sourceUrl,
    updated, tags = [], nav = [], toc = [], hasMermaid, headingId } = d;
  const currentPath = new URL(canonical, 'https://maikho.github.io/').pathname;
  const indexable = kind !== 'not-found';
  const siteTitle = 'AI-KnowledgeBase';
  const topicLinks = nav.map((item) => {
    const active = currentPath === item.url;
    const containsActive = item.articles?.some((article) => currentPath === article.url);
    const articleItems = (articles) => articles.map((article) =>
      `<li>${navLink(article.url, article.title, article.url === currentPath)}</li>`).join('');
    const articles = item.groups?.length ? item.groups.map((group) => {
      const open = group.articles.some((article) => article.url === currentPath);
      return `<li><details class="topic-subgroup"${open ? ' open' : ''}><summary>${escape(group.title)}</summary><ul>${articleItems(group.articles)}</ul></details></li>`;
    }).join('') : articleItems(item.articles ?? []);
    return `<li class="topic-item"><details class="topic-group"${active || containsActive ? ' open' : ''}>
      <summary>${escape(item.title)}</summary>
      <ul class="topic-articles"><li>${navLink(item.url, `Übersicht: ${item.title}`, active)}</li>${articles}</ul>
    </details></li>`;
  }).join('');
  const date = dateLabel(updated);
  const relatedCategory = nav.find((item) => item.title === category);
  const breadcrumb = kind === 'article' && relatedCategory ? `<nav class="crumbs" aria-label="Pfad" data-pagefind-ignore>
    <a href="${escape(base)}">Start</a><span aria-hidden="true">/</span>
    ${navLink(relatedCategory.url, relatedCategory.title, false)}
  </nav>` : '';
  const tagList = tags.length ? `<ul class="tags" aria-label="Schlagwörter">${tags.map((tag) =>
    `<li>${escape(tag)}</li>`).join('')}</ul>` : '';
  const tools = kind === 'article' ? `<div class="article-tools" data-pagefind-ignore>
    ${sourceUrl ? `<a href="${escape(sourceUrl)}">Quelltext auf GitHub</a>` : ''}
    <a href="${repository}/issues/new">Fehler melden oder Verbesserung vorschlagen</a>
  </div>` : '';
  const outline = toc.length ? `<aside class="outline" aria-label="Artikel-Navigation" data-pagefind-ignore>
    <details open><summary>Auf dieser Seite</summary><nav aria-label="Inhaltsverzeichnis"><ol>
    ${toc.map(({ id, title: label, level }) =>
      `<li class="outline-h${[2, 3, 4].includes(Number(level)) ? Number(level) : 2}"><a href="#${escape(encodeURIComponent(id))}">${escape(label)}</a></li>`).join('')}
    </ol></nav></details>
  </aside>` : '';
  return `<!doctype html>
<html lang="de" data-base="${escape(base)}">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta name="theme-color" media="(prefers-color-scheme: light)" content="#F5F7FA">
  <meta name="theme-color" media="(prefers-color-scheme: dark)" content="#101926">
  <title>${escape(kind === 'home' ? title : `${title} | ${siteTitle}`)}</title>
  ${canonical && indexable ? `<link rel="canonical" href="${escape(canonical)}">` : ''}
  ${indexable ? '' : '<meta name="robots" content="noindex">'}
  ${description ? `<meta name="description" content="${escape(description)}">` : ''}
  <meta property="og:type" content="${kind === 'article' ? 'article' : 'website'}">
  <meta property="og:locale" content="de_DE">
  <meta property="og:site_name" content="${siteTitle}">
  <meta property="og:title" content="${escape(title)}">
  ${description ? `<meta property="og:description" content="${escape(description)}">` : ''}
  ${canonical ? `<meta property="og:url" content="${escape(canonical)}">` : ''}
  ${ogImage ? `<meta property="og:image" content="${escape(ogImage)}">
  <meta property="og:image:width" content="1200">
  <meta property="og:image:height" content="627">
  <meta property="og:image:alt" content="Vorschau zu: ${escape(title)}">` : ''}
  <link rel="stylesheet" href="${escape(base)}pagefind/pagefind-ui.css">
  <link rel="stylesheet" href="${escape(base)}assets/site.css">
  <script defer src="${escape(base)}pagefind/pagefind-ui.js"></script>
  ${hasMermaid ? `<script defer src="${escape(base)}assets/mermaid.min.js"></script>` : ''}
  <script defer src="${escape(base)}assets/site.js"></script>
</head>
<body>
  <a class="skip-link" href="#main-content">Zum Inhalt springen</a>
  <header class="masthead" data-pagefind-ignore>
    <div class="masthead-inner">
      <a class="brand" href="${escape(base)}"><span class="brand-mark" aria-hidden="true">KB</span><span>${siteTitle}<small>Technisches Handbuch</small></span></a>
      <div class="masthead-actions">
        <button type="button" class="search-trigger" data-search-open hidden><svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" width="17" height="17"><circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 4 4"/></svg> Suche</button>
        <button type="button" data-theme-toggle aria-pressed="false" hidden>Dunkler Modus</button>
      </div>
    </div>
  </header>
  <dialog id="search-dialog" aria-labelledby="search-title" data-pagefind-ignore>
    <div class="dialog-header"><h2 id="search-title">Wissensbasis durchsuchen</h2><form method="dialog"><button type="submit">Schließen</button></form></div>
    <div id="search"></div>
  </dialog>
  <div class="workspace">
    <nav class="topic-nav" aria-label="Themen" data-pagefind-ignore>
      <p class="eyebrow">Wissensbereiche</p>
      <ul>${topicLinks}</ul>
    </nav>
    <div class="mobile-topic-nav" data-pagefind-ignore>
      <details><summary>Wissensbereiche anzeigen</summary><nav aria-label="Themen"><ul>${topicLinks}</ul></nav></details>
    </div>
    <main id="main-content" tabindex="-1" class="reading-layout${toc.length ? ' has-outline' : ''}${kind === 'home' ? ' home-layout' : ''}">
      <div class="reading-head">
        ${breadcrumb}
        <p class="eyebrow" data-pagefind-ignore>${escape(kind === 'article' ? (category || 'Fachartikel') : kind === 'category' ? 'Wissensbereich' : kind === 'home' ? 'Offene Wissensbasis' : 'Navigation')}</p>
        <h1${headingId ? ` id="${escape(headingId)}"` : ''} data-pagefind-meta="title">${escape(title)}</h1>
        ${(kind === 'home' || kind === 'category') && description ? `<p class="home-intro">${escape(description)}</p>` : ''}
        ${date ? `<p class="date" data-pagefind-ignore>${date}</p>` : ''}
        ${tagList}
      </div>
      ${outline}
      <div class="reading-body"${kind === 'article' && indexable ? ' data-pagefind-body' : ' data-pagefind-ignore'}>
        <div class="prose">${content || ''}</div>
        ${tools}
      </div>
    </main>
  </div>
  <footer class="footer" data-pagefind-ignore>
    <div class="footer-inner">
      <span>AI-KnowledgeBase · <a href="${repository}/blob/main/LICENSE">MIT-Lizenz</a></span>
      <a href="${repository}">Repository auf GitHub</a>
      <a href="${repository}/issues">GitHub Issues</a>
    </div>
  </footer>
  <p id="interaction-status" class="sr-only" role="status"></p>
</body>
</html>
`;
}
