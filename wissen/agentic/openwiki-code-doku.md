---
title: "OpenWiki lokal: Codebelege, Aktualisierung und Schreibfläche"
kind: lab
updated: 2026-12-06
tags: [agentic, dokumentation, openwiki, eval, lokale-llms]
---

# OpenWiki lokal: Codebelege, Aktualisierung und Schreibfläche

OpenWiki kann Agentendokumentation neben dem Quellcode pflegen. Die wichtige Frage ist nicht, ob es Markdown schreibt, sondern ob alte Aussagen nach einer Änderung verschwinden, manuelle Doku unberührt bleibt und der tatsächliche Schreibumfang überprüfbar ist. [Praxisprüfung #9](https://github.com/MaikHo/AI-KnowledgeBase/issues/9).

## Erster ausgeführter Init-Lauf

**06.12.2026 · Linux x64/CPU.** npm-Paket `openwiki@0.9.0`, [Release b7027e3](https://github.com/langchain-ai/openwiki/releases/tag/v0.9.0), [MIT](https://github.com/langchain-ai/openwiki/blob/v0.9.0/LICENSE), Node 24.22.3. Abhängigkeiten installiert ohne globale Installation oder Paket-Lifecycle; das benötigte `better-sqlite3` 12.11.1 aus dem gelockten Paket mit den passenden Node-Headers separat lokal gebaut. Keine Coding-CLI-Integration oder externen Connectoren installiert, keine Tracing-Keys, Telemetrie deaktiviert.

Als OpenAI-kompatibler Endpoint diente [llama.cpp Build 13032](https://github.com/ggml-org/llama.cpp/releases/tag/b13032) mit [Unsloth Qwen3 1.7B Q4_K_M](https://huggingface.co/unsloth/Qwen3-1.7B-GGUF/tree/d7f544eead698dbd1f15126ef60b45a1e1933222), SHA-256 `b139949c5bd74937ad8ed8c8cf3d9ffb1e99c866c823204dc42c0d91fa181897`. Vier CPU-/Batch-Threads, ein Slot, Kontext 12288, Outputlimit 768, Reasoning aus, Temperatur 0, Seed 42. Runner und Endpoint liefen in einem eigenen Linux-Netznamespace, dessen einzige Schnittstelle `lo` war; Endpoint gebunden an `127.0.0.1`, Modell und Pakete vorher bezogen. Kein Zugriff auf Nutzerdaten oder externe Modellanbieter.

Synthetisches C#-Repo mit `QuoteRules.CalculateFee(int seats)`, definierter Ablehnung nichtpositiver Eingaben, fiktiver Gebühr 7 und einem manuell geschriebenen ADR. Der Testordner hatte keinen Remote. Aufruf: `openwiki code --init --print` mit Fokus auf die kleine Fixture; Rückmeldung nach **100,58 s, zehn lokalen Inferenzbearbeitungen am Server**: Exit 1, `Repository planning worker exited without submit_plan.` Der Server war erreichbar, aber die Wiki-Planung wurde nicht abgeschlossen. Keine Fachseiten, kein Claims-Vergleich, kein Nachweis zur Aktualisierung.

**Bereits beim fehlgeschlagenen Init beobachtet:** Das manuelle ADR blieb bytegleich, aber OpenWiki ergänzte das vorhandene `AGENTS.md` um einen verwalteten Abschnitt, schrieb Wiki-Laufmetadaten und erzeugte `.github/workflows/openwiki-update.yml` mit täglichem Trigger und Schreibrechten für Contents und Pull Requests. Die Workflow-Datei wurde nur im synthetischen Testrepo angelegt, weder gepusht noch ausgeführt. Initiierung ist also keine lesende Analyse und der Abbruch rollt angelegte Dateien nicht zurück. Diese Änderungen vor einer Übernahme getrennt vom generierten Markdown prüfen.

**Kein Produkturteil aus einem Lauf.** Fehlende Planabgabe belegt weder einen Netzwerkfehler noch allgemeine Unbrauchbarkeit. Die Baseline aus ADR plus exakter Quellcodesuche liefert die vorgegebenen Ist-Fakten bereits ohne Modell. Ein Vergleich von Pflegeaufwand und veralteten Claims ist erst nach einer erfolgreichen Init-/Update-Kette möglich. Quelle zur beabsichtigten Quellenbindung und No-op-Semantik: [OpenWiki README v0.9.0](https://github.com/langchain-ai/openwiki/blob/v0.9.0/README.md#keep-your-wiki-current). Der IDE-/Browser-Viewer und seine Abhängigkeiten waren nicht Teil dieses Tests.
