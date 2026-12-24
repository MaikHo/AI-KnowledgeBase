'use strict';

const root = document.documentElement;
const base = root.dataset.base;
const toggle = document.querySelector('[data-theme-toggle]');
const preferences = window.matchMedia('(prefers-color-scheme: dark)');
const themeKey = 'maikho-kb-theme';
let explicitTheme = null;
try {
  const saved = localStorage.getItem(themeKey);
  if (saved === 'light' || saved === 'dark') explicitTheme = saved;
} catch {
  // Ohne Storage gelten die Systemeinstellung und die aktuelle Seitenauswahl.
}

function applyTheme() {
  const dark = explicitTheme === 'dark' || (explicitTheme === null && preferences.matches);
  if (explicitTheme === null) delete root.dataset.theme;
  else root.dataset.theme = explicitTheme;
  toggle.setAttribute('aria-pressed', String(dark));
}
if (toggle) {
  toggle.hidden = false;
  applyTheme();
  preferences.addEventListener('change', applyTheme);
  toggle.addEventListener('click', () => {
    explicitTheme = toggle.getAttribute('aria-pressed') === 'true' ? 'light' : 'dark';
    try { localStorage.setItem(themeKey, explicitTheme); } catch { /* Optional. */ }
    applyTheme();
  });
}

const searchDialog = document.querySelector('#search-dialog');
const searchTrigger = document.querySelector('[data-search-open]');
let searchUi;
if (searchDialog && searchTrigger && typeof searchDialog.showModal === 'function') {
  searchTrigger.hidden = false;
  searchTrigger.addEventListener('click', () => {
    searchDialog.showModal();
    const search = document.querySelector('#search');
    if (!searchUi && typeof window.PagefindUI === 'function') {
      try {
        searchUi = new window.PagefindUI({
          element: '#search',
          bundlePath: `${base}pagefind/`,
          baseUrl: base,
          showImages: false,
          showSubResults: true,
          translations: { placeholder: 'Suchbegriff eingeben' },
        });
      } catch {
        search.textContent = 'Die Suche ist derzeit nicht verfügbar.';
      }
    } else if (!searchUi) {
      search.textContent = 'Die Suche ist derzeit nicht verfügbar.';
    }
    search.querySelector('input')?.focus();
  });
  let selectedSearchTarget = null;
  searchDialog.addEventListener('click', (event) => {
    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey ||
        event.shiftKey || event.altKey) return;
    const link = event.target.closest?.('#search a[href]');
    if (!link || link.hasAttribute('download') ||
        (link.target && link.target.toLowerCase() !== '_self')) return;
    const destination = new URL(link.href, window.location.href);
    const current = new URL(window.location.href);
    if (destination.origin !== current.origin || destination.pathname !== current.pathname ||
        destination.search !== current.search || !destination.hash) return;
    let id;
    try { id = decodeURIComponent(destination.hash.slice(1)); } catch { return; }
    selectedSearchTarget = document.getElementById(id);
    if (selectedSearchTarget) searchDialog.close();
    // Keep the browser's default anchor navigation (including history and scrolling).
  });
  searchDialog.addEventListener('close', () => {
    const target = selectedSearchTarget;
    selectedSearchTarget = null;
    if (target) {
      if (!target.hasAttribute('tabindex')) target.setAttribute('tabindex', '-1');
      target.focus({ preventScroll: true });
    } else {
      searchTrigger.focus({ preventScroll: true });
    }
  });
}

const status = document.querySelector('#interaction-status');
for (const block of document.querySelectorAll('.prose pre')) {
  const code = block.querySelector('code');
  if (!code || block.matches('.mermaid') || block.closest('.mermaid')) continue;
  const wrapper = document.createElement('div');
  wrapper.className = 'code-block';
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'code-copy';
  button.textContent = 'Code kopieren';
  button.addEventListener('click', async () => {
    try {
      await navigator.clipboard.writeText(code.textContent);
      status.textContent = 'Code kopiert.';
      button.textContent = 'Kopiert';
      window.setTimeout(() => { button.textContent = 'Code kopieren'; }, 1800);
    } catch {
      status.textContent = 'Kopieren nicht möglich. Der Code kann ausgewählt werden.';
      button.textContent = 'Manuell kopieren';
    }
  });
  block.before(wrapper);
  wrapper.append(button, block);
}

for (const table of document.querySelectorAll('.prose table')) {
  const wrapper = document.createElement('div');
  wrapper.className = 'table-wrap';
  table.before(wrapper);
  wrapper.append(table);
  // Bei tatsächlich überbreiten Tabellen ist der Scrollcontainer per Tastatur erreichbar.
  const adjust = () => {
    if (wrapper.scrollWidth > wrapper.clientWidth) {
      wrapper.tabIndex = 0;
      wrapper.setAttribute('role', 'region');
      wrapper.setAttribute('aria-label', 'Horizontal scrollbare Tabelle');
    } else {
      wrapper.removeAttribute('tabindex');
      wrapper.removeAttribute('role');
      wrapper.removeAttribute('aria-label');
    }
  };
  adjust();
  if (typeof ResizeObserver === 'function') new ResizeObserver(adjust).observe(wrapper);
}

const diagrams = document.querySelectorAll('.prose .mermaid');
if (diagrams.length && window.mermaid) {
  window.mermaid.initialize({ startOnLoad: false, securityLevel: 'strict', suppressErrorRendering: true,
    htmlLabels: false, theme: 'neutral',
    secure: ['secure', 'securityLevel', 'startOnLoad', 'maxTextSize', 'suppressErrorRendering', 'maxEdges',
      'htmlLabels', 'theme', 'themeCSS', 'themeVariables', 'fontFamily', 'altFontFamily'] });
  for (const diagram of diagrams) {
    const fallback = diagram.cloneNode(true);
    window.mermaid.run({ nodes: [diagram], suppressErrors: false }).then(() => {
      if (diagram.querySelector('svg')) {
        diagram.tabIndex = 0;
        diagram.setAttribute('aria-label', 'Mermaid-Diagramm; bei Bedarf horizontal scrollen');
      }
    }).catch(() => {
      diagram.replaceWith(fallback);
    });
  }
}
