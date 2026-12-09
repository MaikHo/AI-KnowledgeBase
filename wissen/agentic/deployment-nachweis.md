---
title: "Vom grünen Build zum überprüfbaren Deployment"
kind: guide
updated: 2026-12-06
tags: [github-pages, ci-cd, verifikation, agentic-ai]
---

# Vom grünen Build zum überprüfbaren Deployment

Ein Build kann erfolgreich sein, obwohl öffentlich noch die vorige Version erreichbar ist. Wer einem Agenten die Veröffentlichung delegiert, sollte daher nicht „CI ist grün“ abnehmen, sondern drei verschiedene Nachweise verlangen: **Quellstand, Deployment und öffentlich ausgelieferter Inhalt**.

## Was die drei Nachweise belegen

| Nachweis | Prüffrage | Was er nicht beweist |
|---|---|---|
| Commit und Build | Wurde der erwartete Commit auf `main` durch einen `push` gebaut und geprüft? | Ein erfolgreicher Pull-Request-Build veröffentlicht noch nichts. |
| Deployment | Ist der eigentliche Veröffentlichungsschritt für diese Revision erfolgreich gelaufen? | Ein grüner Job kann einen absichtlich übersprungenen Schritt enthalten. |
| Öffentliche Ausgabe | Liefert die kanonische URL den neuen Inhalt? Steht der Artikel in Sitemap und internem Suchindex? | Öffentliche Erreichbarkeit und Sitemap belegen keine Aufnahme in externe Suchmaschinen. |

Für den letzten Nachweis reicht HTTP 200 allein nicht. Eine Fehlerseite kann ebenfalls mit 200 antworten; ein Cache kann älteres HTML liefern. Prüfe deshalb zusätzlich eine eindeutige Überschrift oder einen neuen Absatz sowie den Canonical. Bei einem neuen Artikel prüfe auch, ob Sitemap und interne Suche auf denselben Pfad zeigen.

## CI und Veröffentlichungsrecht trennen

**Fakt:** GitHub Pages kann ein geprüftes Artefakt aus einem separaten Build-Job übernehmen. Der Deploy-Job benötigt dafür `pages: write` und `id-token: write`; GitHub empfiehlt ein Deployment-Environment für die Schutzregeln. Der Build-Job braucht diese Veröffentlichungsrechte nicht.

**Projektbeispiel:** Der Workflow dieser KnowledgeBase baut bei Pull Requests und bei Pushes auf `main`. Nur der Veröffentlichungsjob auf `main` erhält die zusätzlichen Rechte. Die CI baut die statische Ausgabe zweimal und vergleicht die Dateihashes. Vor dem Deploy vergleicht sie außerdem den Run-Commit mit dem dann aktuellen Stand von `main`. Bei Abweichung überspringt sie die Veröffentlichung.

**Einordnung:** Der Vergleich reduziert das Risiko, dass ein überholter Workflow alten Inhalt veröffentlicht. Er ist kein atomarer Lock zwischen Git und Pages: `main` kann sich nach der Abfrage weiterbewegen. Eine gemeinsame Concurrency-Gruppe begrenzt konkurrierende Runs, garantiert für sich genommen aber keine Veröffentlichung jedes Pushes. Für die Abnahme deshalb immer den konkreten Deploy-Schritt und die öffentliche Ausgabe prüfen.

## Kleiner Abnahmevertrag für einen Agenten

1. **Vor dem Schreiben:** Zielrepository, Branch und Live-Basispfad festhalten. Markdown ist die Quelle; HTML, Suche und Sitemap sind abgeleitete Artefakte.
2. **Nach dem Push:** Den Commit und den tatsächlich durch `push` gestarteten Actions-Lauf verknüpfen. Ein manueller Lauf wäre hierfür kein Beweis.
3. **Nach dem Deploy:** Die öffentliche Artikel-URL ohne Anmeldung öffnen, neuen Inhalt und Canonical lesen und Artikelpfad in Sitemap und internem Suchindex abgleichen.
4. **Bei einer Abweichung:** Den fehlenden Nachweis benennen. Ist der Run überholt, zuerst den neueren Run prüfen, statt einen alten Commit erneut auszurollen.

**Praxischeck:** Der Veröffentlichungsnachweis für diesen Artikel wird im [zugehörigen Ticket](https://github.com/MaikHo/AI-KnowledgeBase/issues/11) festgehalten. Der Artikel selbst behauptet keinen erfolgreichen Lauf im Voraus.

## Quellen

- [GitHub: benutzerdefinierte Workflows für Pages](https://docs.github.com/en/pages/getting-started-with-github-pages/using-custom-workflows-with-github-pages)
- [GitHub: Concurrency in Actions](https://docs.github.com/en/actions/concepts/workflows-and-actions/concurrency)
- [Pages-Workflow dieser KnowledgeBase, geprüfter Ausgangsstand](https://github.com/MaikHo/AI-KnowledgeBase/blob/8893d1a0fe67a83a4f659aabac1e78c2e1f5845d/.github/workflows/pages.yml)

## ExecuTorch: Export, Backend und Zielgerät getrennt abnehmen

**Geprüft am 09.12.2026:** [Optimum ExecuTorch v0.1.0](https://github.com/huggingface/optimum-executorch/releases/tag/v0.1.0) (`7ae7993e4048`, 05.11.2025), zusätzlich Entwicklungsstand `dc779b7fb1f2` (28.10.2026). [Apache-2.0 für den Exporter](https://github.com/huggingface/optimum-executorch/blob/7ae7993e4048b33cbd911f64cfd7eb53dd4d66ea/LICENSE), Modellgewichte und Runtime-Abhängigkeiten separat prüfen. Die [Release-Abhängigkeiten](https://github.com/huggingface/optimum-executorch/blob/7ae7993e4048b33cbd911f64cfd7eb53dd4d66ea/pyproject.toml) sind kein Lockfile der vollständigen Kombination.

**Fakten aus dem Code:** Der Python-Exporter wandelt ein Hugging-Face-/PyTorch-Modell in ein ExecuTorch-Programm um. Rezepte wählen die Zielabstraktion, beispielsweise [XNNPACK](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/recipes/xnnpack.py) oder [Core ML](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/recipes/coreml.py). Der [Exportpfad](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/convert.py#L73-L90) schreibt je nach Rezept benannte `.pte`-Programme. Export auf dem Entwicklungsrechner und Ausführung durch den [ExecuTorch-Runner auf dem Ziel](https://huggingface.co/docs/transformers/en/community_integrations/executorch) sind verschiedene Schritte. `.pte` ist weder ONNX noch ein GGUF-Modell für Ollama; es ist ein eigenes Deployment für eine passende Runtime.

**Lehrreicher Quellcodebefund:** Das [v0.1.0-XNNPACK-Rezept](https://github.com/huggingface/optimum-executorch/blob/7ae7993e4048b33cbd911f64cfd7eb53dd4d66ea/optimum/exporters/executorch/recipes/xnnpack.py) meldet bereits, welche Operatoren an das Backend übergeben werden. Im [neueren Entwicklungsstand](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/recipes/xnnpack.py#L46-L67) prüft der Exporter zusätzlich, ob der installierte Partitioner BF16 tatsächlich berücksichtigt, statt nur auf Versionsstrings oder akzeptierte Flags zu vertrauen. Bei fehlender Unterstützung gibt es im [konkreten Codepfad](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/recipes/xnnpack.py#L110-L142) eine Warnung zum portablen Fallback bzw. einen Abbruch, wenn affine quantisierte Operatoren dafür keinen portablen Kernel haben. Nicht auf den alten Release oder andere Backends verallgemeinern.

**Abnahmevorschlag:** Modell-/Tokenizer-Revision, Rezept, Exporter-/Runtime-Version und Hash des Programms festhalten. Pro Zielplattform getrennt prüfen: (1) Programm lädt, (2) feste Eingabe liefert den erwarteten Output, (3) vorgesehene Operatoren laufen nachweislich im Zielbackend statt im Fallback, (4) reale Latenz und Spitzenspeicher mit einem repräsentativen Kontext bleiben im Budget. Numerische Toleranz bzw. erwartete Tokenfolge je Aufgabe vorab definieren. Keine erfolgreichen GPU-, Accelerator- oder Laufzeittests behaupten, wenn nur das Artefakt geschrieben wurde. Hub-Revision bewusst pinnen; [`trust_remote_code`](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/__main__.py#L40-L90) ausgeschaltet lassen, solange fremder Modellcode nicht ausdrücklich geprüft und nötig ist.

**Einordnung:** Interessant für eine Anwendung, die ein bestimmtes Modell direkt auf einem Endgerät mitliefert. Für eine .NET-App mit vorhandenem lokalem Inferenzdienst würde ich beim HTTP-Adapter bleiben. ExecuTorch erst prüfen, wenn Offline-Einbettung, Modell/Backend und eine wartbare native Integrationsgrenze konkret benötigt werden. Quellcode gelesen, kein Modell exportiert oder ausgeführt.

[Vertiefung: Reproduktion und Fixnachweis über zwei CI-Stände](ci-reproduktion-und-fixnachweis.md).
