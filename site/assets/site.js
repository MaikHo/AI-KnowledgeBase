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
  searchDialog.addEventListener('close', () => searchTrigger.focus());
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
      if (diagram.querySelector('svg[aria-roledescription="sequence"]')) {
        diagram.tabIndex = 0;
        diagram.setAttribute('aria-label', 'Mermaid-Sequenzdiagramm; bei Bedarf horizontal scrollen');
      }
    }).catch(() => {
      diagram.replaceWith(fallback);
    });
  }
}
