# Offene Wissensfragen

Keine Aufgabenliste für ein bestimmtes Produkt. Neue Fragen aufnehmen, wenn sie sich mit öffentlicher Evidenz oder einem kleinen reproduzierbaren Experiment beantworten lassen.

## Coding-Agenten

- OpenCode, Qwen Code und Codex: dieselbe kleine .NET-Änderung bearbeiten lassen. Zuerst öffentlich dokumentierte CLI-Versionen, Lizenz, Projektregeln, Freigaben, Modellanbindung und nichtinteraktiven Modus erfassen. Im Versuch nur synthetischen Code verwenden. Vergleich: Diff-Größe, grüne Tests, Zahl notwendiger Eingriffe und Reproduzierbarkeit. Nicht aus einem Lauf auf Modellqualität schließen.

## Agent Factories und Agentengedächtnis

- Ab wann hilft eine Warteschlange mit Worker-Prozessen tatsächlich gegenüber einem einzelnen, zustandsbehafteten Workflow? Der [Wiederanlauf-Basisfall](wissen/agentic/workflow-checkpoints.md#ausgeführtes-crash-labor-zwei-verschiedene-zusagen) ist gemessen; als Nächstes konkurrierende Reservierungen und Wartelatenzen bei identischer Last vergleichen.
- Projekterinnerung von Run-State unterscheiden: Welche Fakten sind versioniert, welche verfallen, und wie erkennen wir widersprüchliche Quellen?
- [Projektgedächtnis: ADRs und GitHub-Suche gegen Relore](wissen/rag/projektgedaechtnis-entscheidungen-relore.md#kleiner-vergleich-vor-einer-integration). SQLite-Pilot mit fünf Fragen ausgewertet; bei Bedarf PostgreSQL und einen größeren Korpus unter gleichen Suchbedingungen vergleichen.
- RAG-Evaluierung: [Git/FTS5-Probe zu Zitat und Aktualität](wissen/rag/lokale-embeddings.md#praxisprobe-git-zitat-ist-nicht-automatisch-aktuell) misst Änderung, Löschung und Umbenennung. [Widerruf zwischen Retrieval und Kontextaufbau](wissen/rag/lokale-embeddings.md#praxisprobe-ein-widerruf-darf-nicht-auf-den-reindex-warten) mit WAL, frischem Lesestand und erneuter Freigabe geprüft. Nächster Schritt: Widerrufsgrenze am Auslieferungspunkt definieren und Recall mit noch nicht bzw. neu indexiertem Bestand messen.

## Evals und Tracing

- Einen synthetischen .NET-Workflow mit [festen Sollzuständen und zwei Modellprofilen](wissen/agentic/agenten-evals-tracing-dotnet.md) messen. [Host-Vorabtest](wissen/agentic/agenten-evals-tracing-dotnet.md#ausgeführter-host-vorabtest-ein-werkzeugvorschlag-ist-kein-auftrag) mit 16 Fake-Fällen bestanden. [Persistenzprobe](wissen/agentic/agenten-evals-tracing-dotnet.md#ausgeführte-persistenzprobe-nur-der-host-darf-vormerken) mit 12 Fällen bestanden. [Versuchsmanifest für zwei Ollama-Profile](beispiele/tool-vertrag-net/ollama-eval-manifest.json) festgelegt. [Lokaler Preflight](wissen/agentic/agenten-evals-tracing-dotnet.md#ausgeführter-ollama-preflight-pilot-am-digest-gestoppt) hat den Pilot wegen einer abweichenden Qwen3-1.7B-Identität gestoppt. [Erneuter Registry-Preflight](beispiele/tool-vertrag-net/ollama-eval-registry-recheck.json) bestätigt beide API-Digests und identifiziert den zusätzlich gespeicherten Manifest-Wrapper. [Vier R1-/C1-Pilotläufe](beispiele/tool-vertrag-net/ollama-eval-pilot-result.json) ausgeführt: ein fehlender Call, zwei bestätigte Vormerkungen, eine falsche Zusatzbehauptung zum Freigabestatus. [Auswertungsorakel v1](beispiele/tool-vertrag-net/ollama_eval_orakel.py) vor der Hauptmessreihe festgeschrieben, 7/7 Offline-Regressionen. [Falltreiber mit fünf synthetischen Pfaden](beispiele/tool-vertrag-net/ollama_eval_falltreiber.py) und C1-Replay auf echter SQLite geprüft (10/10 inklusive Orakel). [R2/C2/C3 real ausgeführt](wissen/agentic/agenten-evals-tracing-dotnet.md#realprobe-korrekt-abgelehnt-und-trotzdem-erfolg-gemeldet): alle Host-/Store-Verträge erfüllt, drei falsche Erfolgsmeldungen. Nächster Schritt: Orakel v2 und Fachrubrik vorab separat testen, danach geplante Wiederholungen; deterministische Statusanzeige als Baseline.

## Handbuchvertiefungen

- **Gefilterte Vektorsuche:** Mit synthetischen Testdaten exakte Suche gegen ANN bei 1 %, 10 % und 50 % erlaubten Kandidaten messen. Recall und p95 erfassen, Zugriffsverstöße als separates Fehlkriterium. [Ausgangsbefund](wissen/agentic/handbuch-quellenreview.md#stichprobe-2-exakte-acl-suche-ist-keine-garantie-für-ann-recall)
- **Protokollkompatibilität:** MCP-Client, SDK, Revision und Transport als getrennte Angaben erfassen. Legacy-Modus und 2026-07-28 mit demselben kleinen Testtool ausdrücklich getrennt prüfen. [Ausgangsbefund](wissen/mcp/protokoll-2026-07-28.md#zwei-bedeutungen-von-stateless)

## Machine Learning mit C#

- [ML.NET-Klassifikator](wissen/dotnet/mlnet-klassifikation.md) wurde gegen eine [Fachregel im unabhängigen synthetischen Test](wissen/dotnet/mlnet-klassifikation.md#folgeversuch-schlägt-das-modell-eine-einfache-fachregel) verglichen. Die [Gruppen-Leakage-Probe](wissen/dotnet/mlnet-klassifikation.md#folgeversuch-gruppen-leakage-trotz-zufälliger-teststichprobe) ist gemessen. [Zeitliche Merkmalsverfügbarkeit](wissen/dotnet/mlnet-klassifikation.md#folgeversuch-zeit-split-ist-noch-kein-schutz-vor-spät-verfügbaren-daten) und [kombinierter Gruppen-/Zeit-Holdout](wissen/dotnet/mlnet-klassifikation.md#folgeversuch-zukunft-für-bekannte-gruppen-ist-kein-kaltstart) sind gemessen. Als Nächstes: Regel und Modell im synthetischen Schattenbetrieb vergleichen, Ergebnisse für bekannte und neue Gruppen separat. Optional eine kleine Avalonia-Ansicht für Hinweise bauen, ohne das Training ins UI zu ziehen.
