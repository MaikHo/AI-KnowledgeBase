import assert from 'node:assert/strict';
import test from 'node:test';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';

const script = readFileSync(new URL('./assets/site.js', import.meta.url), 'utf8');
const page = 'https://maikho.github.io/AI-KnowledgeBase/wissen/agentic/agenten-evals-tracing-dotnet/';

function setup(url = page) {
  const handlers = {};
  const focused = [];
  const attributes = new Map();
  const heading = {
    hasAttribute: key => attributes.has(key),
    setAttribute: (key, value) => attributes.set(key, value),
    focus: options => focused.push(['heading', options?.preventScroll === true]),
  };
  const trigger = {
    addEventListener: () => {},
    focus: options => focused.push(['trigger', options?.preventScroll === true]),
  };
  let closed = 0;
  const dialog = {
    showModal() {},
    addEventListener: (key, handler) => { handlers[key] = handler; },
    close: () => { closed++; handlers.close(); },
  };
  const document = {
    documentElement: { dataset: { base: '/AI-KnowledgeBase/' } },
    querySelector: key => ({ '#search-dialog': dialog, '[data-search-open]': trigger })[key] ?? null,
    querySelectorAll: () => [],
    getElementById: id => id === 'durchsatz-qualität' ? heading : null,
  };
  vm.runInNewContext(script, {
    document, URL, localStorage: { getItem: () => null },
    window: { location: { href: url }, matchMedia: () => ({ matches: false }) },
  });
  const click = (href, options = {}) => {
    const { target = '', download = false, ...eventOptions } = options;
    const link = { href, target, hasAttribute: name => name === 'download' && download };
    const event = {
      defaultPrevented: false, button: 0, ctrlKey: false, metaKey: false,
      shiftKey: false, altKey: false, target: { closest: () => link },
      preventDefault: () => { throw Error('Must preserve default browser navigation'); },
      ...eventOptions,
    };
    handlers.click?.(event);
  };
  return { click, closeNormally: () => handlers.close(), closed: () => closed, focused, attributes };
}

test('normal activation of a dynamically rendered same-page fragment closes the dialog and focuses the heading', () => {
  const s = setup();
  s.click(page + '#durchsatz-qualit%C3%A4t');
  assert.equal(s.closed(), 1);
  assert.deepEqual(s.focused, [['heading', true]]);
  assert.equal(s.attributes.get('tabindex'), '-1');
  s.closeNormally();
  assert.deepEqual(s.focused.at(-1), ['trigger', true]);
});

test('same fragment clicked again also closes, without depending on hashchange', () => {
  const url = page + '#durchsatz-qualit%C3%A4t';
  const s = setup(url);
  s.click(url);
  assert.equal(s.closed(), 1);
  assert.deepEqual(s.focused, [['heading', true]]);
});

test('modified clicks, non-self targets and downloads keep their normal behavior', () => {
  const s = setup();
  for (const options of [{ ctrlKey: true }, { metaKey: true }, { shiftKey: true },
    { altKey: true }, { button: 1 }, { target: '_blank' }, { download: true }, { defaultPrevented: true }]) {
    s.click(page + '#durchsatz-qualit%C3%A4t', options);
  }
  assert.equal(s.closed(), 0);
});

test('cross-page and missing/invalid fragment links do not take the same-page route', () => {
  const s = setup();
  for (const url of [page + '#not-found', page + '#%ZZ', page, page + '?other=1#durchsatz-qualit%C3%A4t',
    page.replace('agenten-evals-tracing-dotnet', 'another') + '#durchsatz-qualit%C3%A4t',
    'https://example.com/#durchsatz-qualit%C3%A4t']) s.click(url);
  assert.equal(s.closed(), 0);
});

test('closing without selecting a search result returns focus to the opener', () => {
  const s = setup();
  s.closeNormally();
  assert.deepEqual(s.focused, [['trigger', true]]);
});
