# OpenWiki: Lesbarer Wiki-Treffer und aktueller Quellbeleg

Synthetische Komponentenprobe für OpenWiki 0.11.0, kein CLI-Init oder Modelltest. Der tatsächliche Retrieval-Code wird unverändert aus dem gepinnten MIT-Quellstand geladen. Die vier minimal benötigten npm-Pakete sind auf die Versionen und Integritätswerte aus dessen Lockfile gebunden; keine Lifecycle-Skripte, keine globale Installation.

## Wiederholen

Mit Git, npm und Node.js 24.24.0 (Linux geprüft). In einem **neuen, eigenen** Arbeitsverzeichnis ausführen, nicht in einem bestehenden Produktiv- oder Wiki-Repository:

```sh
# Aus dem KnowledgeBase-Checkout:
work="$(mktemp -d)"
cp -R beispiele/openwiki-retrieval-beleg/. "$work/"
cd "$work"
git clone --depth 1 --branch v0.11.0 https://github.com/langchain-ai/openwiki.git openwiki
git -C openwiki rev-parse HEAD
# Erwartet: 777fd9f70eb0aa11ffaee519167b99a3d2d34419
npm ci --prefix deps --ignore-scripts --no-audit --no-fund
ln -s ../deps/node_modules openwiki/node_modules
mkdir -p home
env -i PATH="$PATH" HOME="$PWD/home" node --experimental-transform-types probe.mjs
```

Der lokale Node-Resolver lädt die unveränderten TypeScript-Dateien am gepinnten Commit; Node muss TypeScript-Transformation unterstützen. Einrichtung benötigt Downloads, der eigentliche Probe-Prozess enthält keine API-Keys und ruft weder Modell noch CLI auf. Instrumentierte Node-Socket- und Fetch-Aufrufe werden blockiert und als Versuch gezählt; keine Betriebssystem-Sandbox. Die Probe erstellt selbst ein temporäres Git-Repo mit C#-Quelle, manueller ADR-Datei und **absichtlich von Hand geschriebenem** Wiki in `docs/generated-wiki/`; die von der Probe angelegten Fixture-/Config-Verzeichnisse werden danach entfernt.

Erwartete Ausgabe ohne Node-Experimentalhinweis:

```text
before: wiki hit and source existed, recorded digest matched
after rename: identical wiki hit/read/provenance, old source missing, new digest differs
manual ADR and generated fixture unchanged; git status clean; no generate/update, model or instrumented network calls
```

Die Probe verifiziert die Suche/Section-Lektüre samt gespeicherter Provenienz vor und nach einem linearen Rename-/Änderungscommit. Die frühere Datei fehlt danach und der neue Inhalt hat einen anderen Digest. Wiki und Claim bleiben absichtlich unverändert; `searchWiki` und `readWikiSections` liefern trotzdem dieselbe Antwort. Das ist kein fehlgeschlagenes OpenWiki-Update: Ein Update wird bewusst nicht aufgerufen. Die eigentliche Abnahme eines lokalen Modelllaufs Init → Rename → Update → No-op bleibt offen.

Primärquelle: [OpenWiki v0.11.0, readPageProvenance](https://github.com/langchain-ai/openwiki/blob/777fd9f70eb0aa11ffaee519167b99a3d2d34419/src/retrieval/wiki.ts#L748-L795).
