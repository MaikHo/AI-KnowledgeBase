---
title: "NVIDIA SkillSpector als Vorprüfung für fremde Skills"
kind: guide
updated: 2026-12-11
tags: [agent-skills, nvidia, security, supply-chain]
description: "Statischer Scan ist nützlich, beweist aber weder Vollständigkeit noch Offline-Betrieb oder erlaubte Wirkungen."
---

# NVIDIA SkillSpector als Vorprüfung für fremde Skills

**Quellenstand: 09.12.2026.** [NVIDIA SkillSpector v2.13.9](https://github.com/NVIDIA/SkillSpector/releases/tag/v2.13.9), `9af01233e8f7`, [Apache-2.0](https://github.com/NVIDIA/SkillSpector/blob/9af01233e8f77a83c230829787e243e56d5c24e7/LICENSE). NVIDIA trennt im [Trust Pipeline](https://github.com/NVIDIA/skills/blob/main/docs/agent-skill-trust-pipeline.mdx) Sicherheitsprüfung, Bewertung der tatsächlichen Agentenleistung und Signatur/Veröffentlichung. Das sind verschiedene Aussagen.

## Was ein Scannerlauf aussagt

- **Statisch oder semantisch:** [`--no-llm`](https://github.com/NVIDIA/SkillSpector/blob/9af01233e8f77a83c230829787e243e56d5c24e7/src/skillspector/cli.py#L665-L674) schaltet die semantische Modellprüfung ab. Mit einem externen Modell kann Skillmaterial die eigene Umgebung verlassen; kein Provider automatisch aktivieren. Auch ein lokales Modell ist ein prüfbedürftiger Auswertungsschritt, kein Autorisierer.
- **Statisch heißt nicht automatisch offline:** Die [OSV-Dokumentation am Tag](https://github.com/NVIDIA/SkillSpector/blob/9af01233e8f77a83c230829787e243e56d5c24e7/README.md#vulnerability-lookups-sc4) beschreibt Live-Abfragen für bekannte Abhängigkeitsschwachstellen sowie lokale Datenbank-Snapshots. Andere Features können ebenfalls Netzwerkverkehr auslösen. Für Local First nur einen lokal bereitgestellten, versionsgebundenen Prüfeingang, Offline-Snapshot und erzwungenen Netzausschluss verwenden. Datum und Abdeckung des Snapshots mit dokumentieren. Externe Referenzen nicht automatisch verfolgen.
- **Leer ist nicht vollständig:** [`--fail-on-incomplete` und `--min-coverage`](https://github.com/NVIDIA/SkillSpector/blob/9af01233e8f77a83c230829787e243e56d5c24e7/src/skillspector/cli.py#L765-L784) markieren Integrationspunkte für CI. Version, Prüfprofil, tatsächlich gescannte Dateien, ausgelassene Bereiche und Befunde zusammen betrachten. Ausgeschlossene Bereiche oder nicht erfolgte semantische Analyse transparent halten. Keine von der untersuchten Quelle mitgebrachte Baseline ungeprüft verwenden.
- **Keine Laufzeitfreigabe:** Ein Scan sagt nichts darüber, ob ein legitimer Upload, Schreibzugriff oder Cloud-Job für diesen Auftrag erlaubt ist. Scanner ohne produktive Tokens, private Chats und Schreibrechte ausführen; späterer Anwendungs-Host erzwingt Rechte, Budget und Zweck separat. Eine Signatur kann Herkunft/Integrität attestieren, nicht fachliche Eignung oder Genehmigung.

## Empfohlener Prüfpfad

Revision/Digest und Lieferumfang festhalten → manuelle Prüfung von Skripten, Quellen, Tools und Zielen → statischen Bericht samt Coverage prüfen → einen erlaubten und einen abgewiesenen Vorgang in der isolierten Testumgebung des Zielhosts beobachten → erst dann gezielt freigeben. Ein Skill nach dem [Hugging-Face-Muster](hugging-face-skills.md) kann bei diesem Prozess sinnvoll in einen **lesenden** und einen **extern schreibenden** Ablauf zerfallen. Für den ersten wäre ein grüner Scan ein zusätzlicher Nachweis; für den zweiten wären ausdrückliche Berechtigung und Zielprüfung weiterhin nötig.

**Prüfumfang:** Dokumentation und CLI-Quellcode geprüft. SkillSpector nicht installiert oder ausgeführt; keine Aussage zu Trefferquote oder Betriebsreife.

## Prüfbereich und signierten Lieferumfang abgleichen

**Quellenprüfung 11.12.2026:** Die [NVIDIA-Trust-Pipeline](https://docs.nvidia.com/skills/agent-skill-trust-pipeline) beschreibt den SkillSpector-Lauf im ersten Tier des SkillEvaluator auf einer vorbereiteten Teilmenge. Ausgewiesene Artefakt- und Evaluationsbäume sind nicht in diesem Scan enthalten, während die separate Signatur das Verzeichnis bezieht. Deshalb bei der Übernahme den gescannten Dateisatz und den tatsächlich installierten Lieferumfang nebeneinander dokumentieren. Eine gültige Signatur macht eine ausgeschlossene Datei nicht nachträglich geprüft. Kein Scannerlauf ausgeführt; der Abschnitt beschreibt die Pipeline, nicht den Standardumfang jedes direkten CLI-Aufrufs. Die Unterscheidung zwischen Anleitung und Rechten bleibt wie in [Handbuch Kap. 5.1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/05_Skills_Commands_und_Hooks/01_Skills.md).
