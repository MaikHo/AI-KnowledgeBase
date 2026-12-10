# Statische AI-KnowledgeBase

Die Originalartikel bleiben in `wissen/<thema>/<slug>.md` und sind die einzige Wissensquelle. Ihre HTML-Seiten, der Suchindex und die PNG-Vorschaubilder sind Build-Artefakte. Das eigene Layout „Technisches Handbuch“ verwendet kein Site-Framework. Die Website ist eine GitHub-Pages-Projektseite unter `/AI-KnowledgeBase/`, getrennt vom Deployment der persönlichen Website.

## Lokal bauen und prüfen

CI: Node.js 24.23.0 und Python 3.12.16 unter Ubuntu 24.04. npm- und Python-Abhängigkeiten sind festgeschrieben. Python/Pillow wird nur für die Vorschaubilder gebraucht.

```sh
python3 -m venv "$HOME/.venvs/aikb-pages"
. "$HOME/.venvs/aikb-pages/bin/activate"
python -m pip install --only-binary=:all: --require-hashes -r site/requirements.txt
(cd site && npm ci && npm test && npm run build && npm run check)
```

Die Vorschau am echten Basis-Pfad prüfen:

```sh
preview="$(mktemp -d)"
cp -R site/dist "$preview/AI-KnowledgeBase"
python3 -m http.server 4173 --bind 127.0.0.1 --directory "$preview"
```

Danach `http://127.0.0.1:4173/AI-KnowledgeBase/` öffnen. Canonical und Open Graph verweisen auch lokal absichtlich auf die öffentliche Zieladresse. `dist` wird nicht eingecheckt.

## Inhalts- und Vertrauensgrenzen

- Die Freigabeliste umfasst `wissen/<thema>/<slug>.md` sowie ausschließlich referenzierte Rasterbilder in den zugehörigen Unterordnern `assets/` oder `media/`. Keine Repository-Kopie, symbolischen Links oder extern eingebundenen Bilder. Beispiele, Redaktionsregeln und Wochenberichte sind keine Pages-Inhalte; freigegebene Linkziele außerhalb der Artikel führen zu GitHub.
- Der Parser interpretiert kein HTML aus Artikeln. Link- und Bildpfade werden als Daten geprüft. Mermaid wird nur für Seiten mit Diagrammen geladen und im strikten Modus verwendet; Redaktionshinweise zur Aktivierung unsicherer Optionen sind nicht zulässig. Keine Cookies, kein Service Worker. Theme-Präferenz hat einen eigenen lokalen Schlüssel.
- Artikelpfad und Sprungmarken bleiben stabil. Bei Umbenennung zuerst eine geprüfte Weiterleitung oder einen alten Stub vorsehen. Fehlende Ziele werden nicht still entfernt. Tags und Datum kommen aus dem Frontmatter; zusätzliche Kurzbeschreibungen können dort oder im Build hinterlegt werden. GitHub-Schreibaufträge für Scout und Issue-Monitor bleiben getrennt.

## Lizenzen und Build-Abhängigkeiten

- [markdown-it](https://github.com/markdown-it/markdown-it/blob/master/LICENSE) und [YAML](https://github.com/eemeli/yaml/blob/main/LICENSE) (MIT), [GitHub Slugger](https://github.com/Flet/github-slugger/blob/master/LICENSE) (ISC), [highlight.js](https://github.com/highlightjs/highlight.js/blob/main/LICENSE) (BSD-3-Clause).
- [Pagefind](https://github.com/Pagefind/pagefind/blob/main/LICENSE) und [Mermaid](https://github.com/mermaid-js/mermaid/blob/develop/LICENSE) (MIT) sind lokal bereitgestellt. Versions- und Integritätswerte stehen in `package-lock.json`. Herausgegebene Lizenzhinweise der ausgelieferten Bibliotheken landen im Build.
- [Pillow](https://github.com/python-pillow/Pillow/blob/13.0.0/LICENSE) (MIT-CMU) und [DejaVu Fonts 2.37](https://dejavu-fonts.github.io/Download.html) sind nur Build-Eingaben. Die unveränderte TTF und ihr Lizenztext stehen in `vendor/`. TTF-SHA-256: `e6476c1b80502924294eed40894c5b18e06c181444ca953e5334262df9c27724`. Nicht als Webfont ausgeliefert.

## GitHub Pages einrichten und abnehmen

Einmalig in **MaikHo/AI-KnowledgeBase → Settings → Pages → Build and deployment → Source: GitHub Actions** wählen. Falls das Environment manuell konfiguriert wird, nur `main` als Deployment-Branch. Keine CNAME-Änderung und kein zweites Repository.

Der [Workflow](../.github/workflows/pages.yml) prüft PRs gegen `main` ohne Deployment. Ein Push bzw. manueller Start auf `main` übergibt ausschließlich das geprüfte Artefakt; nur der separate Deployment-Job erhält `pages: write` und `id-token: write`. Er überspringt veraltete Läufe. Ein fehlgeschlagener Test veröffentlicht nichts.

Ein Push mit dem automatischen `GITHUB_TOKEN` eines anderen Workflows [löst keinen nachgelagerten Push-Lauf aus](https://docs.github.com/en/actions/concepts/security/github_token#when-github_token_triggers_workflow_runs). Einen echten redaktionellen Commit als Auslöser prüfen. Wenn ein Lauf fehlt, als Rückfall **Run workflow → main** verwenden.

Nach Veröffentlichung prüfen: direkte URLs beider Vibe-Coding-Artikel samt Ressourcen und Unicode-Sprüngen, lokale Suche, Vorschaukopf und öffentlich abrufbare PNGs, Sitemap sowie Desktop/Smartphone, Tastatur, beide Farbschemata, Codekopie und Mermaid. Die tatsächliche LinkedIn-Vorschau lässt sich ohne Beitrag im [Post Inspector](https://www.linkedin.com/post-inspector/) prüfen. Die persönliche Root-Site dient als unveränderte Kontrollprobe.

Neu veröffentlichte Artikel in Agentic Engineering oder C# & .NET erscheinen
unter **Weitere Artikel**, bis sie in `topic-groups.mjs` einem Thema
zugeordnet werden. Menügruppen ändern weder Markdown-Pfade noch öffentliche
Artikel-URLs. Bereichsübersicht und Navigation verwenden dieselbe Zuordnung.
