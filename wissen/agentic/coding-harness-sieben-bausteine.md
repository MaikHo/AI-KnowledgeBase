---
title: "Coding-Harness: Sieben Bausteine an einem Git-Ticket erklärt"
kind: guide
updated: 2026-12-12
tags: [agentic, coding-agenten, opencode, architektur]
---

# Coding-Harness: Sieben Bausteine an einem Git-Ticket erklärt

Für ein Ticket soll ein Coding-Agent eine fehlerhafte Validierung korrigieren. Das Modell schlägt Code vor. Der **Coding-Harness** ist die Laufzeit, die ihm die passende Datei zeigt, Änderungen ausführt, Tests startet und weiß, wann Schluss ist. Ein darüberliegender **Agent Host** kann den Auftrag über mehrere Sitzungen hinweg verwalten. Er muss dazu nicht selbst Dateien editieren.

## Wer macht was?

Die Gliederung lehnt sich an [Barbaste et al., §2.3, Tabelle 1](https://arxiv.org/html/2609.00006v1#S2.SS3) an. Der folgende Ablauf ist ein eigenes Beispiel, keine Wiedergabe einer Messung.

| Baustein | Im Beispiel |
| --- | --- |
| Agent Loop | Findet den betroffenen Validator, schreibt einen Änderungsvorschlag und reagiert auf die Testergebnisse. Nach einem vorgegebenen Limit endet der Lauf mit einem überprüfbaren Zwischenstand. |
| Modellintegration | Wählt das Modell, baut Anfragen im jeweiligen Provider-Format und zählt die Nutzung. |
| Werkzeuge | Lesen Repository-Dateien, ändern den Arbeitsbaum und führen die freigegebenen Tests aus. |
| Kontext und Gedächtnis | Legen relevante Codeausschnitte und vorherige Befunde in den Modellkontext. Die vollständige Sitzung ist nicht dasselbe wie dieser Ausschnitt. |
| Berechtigungen und Schutz | Erlauben nur benötigte Aktionen. Ein grüner Test räumt dem Worker kein Merge-Recht ein. |
| Orchestrierung | Ein Worker reicht hier. Falls ein zweiter Worker den Diff prüft, bekommt er den exakten Commit und einen begrenzten Auftrag. |
| Erweiterbarkeit | Ein Skill kann beschreiben, wie ein Regressionstest aufgebaut ist. Die Berechtigung, ein Werkzeug aufzurufen, stammt nicht aus dem Skill. |

CLI und HTTP-Schnittstelle sind Zugänge zur Laufzeit. Der Agent Host hält außerhalb davon fest, welches Ticket zur Bearbeitung kam, welcher Commit geprüft wurde und welche Freigabe noch fehlt. Die Suche nach der betreffenden C#-Methode kann Dateimuster und Symbole nutzen; davon getrennt kann eine Wissenssuche die fachliche Validierungsregel mit Quellenbeleg finden.

## Belegt: OpenCode-Stand der Studie und spätere Quelle

Der [Preprint v1](https://arxiv.org/abs/2609.00006v1) vom 15.07.2026 untersucht elf ausgewählte Coding-Harnesses; OpenCode steht in Tabelle 3 als **v1.17.18**. §13 beschreibt unter anderem, dass die Autoren in der Stichprobe keine Vektorsuche **im Quellcodebestand** fanden. Das ist keine Aussage darüber, ob RAG für Fachwissen nützlich ist. Der Preprint ist auch kein Vergleich von Kosten, lokaler Parallelität oder Ergebnisqualität.

Späterer, separat geprüfter Stand: **OpenCode v2.5.1**, Commit `d98c6c183c72`. Der [V2-Sitzungsvertrag](https://github.com/anomalyco/opencode/blob/d98c6c183c72d0f9aa66108721b2a27c04936df2/specs/v2/session.md#L98-L103) trennt den vollständigen Verlauf vom aktiven Modellverlauf nach Compaction. Der [Quellcode](https://github.com/anomalyco/opencode/blob/d98c6c183c72d0f9aa66108721b2a27c04936df2/packages/core/src/session/compaction.ts#L949-L986) meldet den Abschluss der Compaction für dieselbe Session-ID. Beides ist kein Beleg dafür, dass ein übergeordneter Auftrag einen Prozessabsturz übersteht. Dafür braucht der Host einen eigenen Zustand, wie im [Handbuch, Kapitel 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md#L17-L27) beschrieben.

## Abnahmevorschlag für einen eigenen Host

In einem synthetischen Repo ein Ticket bearbeiten, nach dem Test den Worker beenden und mit einer neuen Sitzung weiterarbeiten. Es zählt, dass Ticket, geprüfter Commit, Testergebnis und ausstehende Freigabe im Host wieder korrekt erscheinen. Gegenprobe: Nach dem Test den Commit ändern. Der Host darf den alten Nachweis nicht für den neuen Commit akzeptieren. Dafür genügt zunächst ein Fake-Worker und derselbe Prüfsatz für C# und Python; ein Test mit echtem OpenCode wäre eine getrennte Aussage. **Hier nur Quellen geprüft, kein Lauf ausgeführt.**

Weiter: [Erinnerung, Nachweis und Freigabe trennen](coding-harness-erinnerung-nachweis-freigabe.md) · [Workflow-Checkpoints](workflow-checkpoints.md) · [Kontext- und Run-Budgets](kontext-und-run-budgets.md) · [Rechercheauftrag #92](https://github.com/MaikHo/AI-KnowledgeBase/issues/92).
