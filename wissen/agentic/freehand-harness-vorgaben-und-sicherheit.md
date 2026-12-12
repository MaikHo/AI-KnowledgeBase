---
title: "Freehand: Weniger Vorgaben im Agent Harness sind nicht weniger Sicherheit"
kind: guide
updated: 2026-12-10
tags: [context-engineering, budgets, opencode, tools, evaluation]
description: "Was der Freehand-Vergleich tatsächlich misst und wie sich die Idee lokal testen lässt, ohne Rechte oder Abnahme zu lockern."
---

# Freehand: Weniger Vorgaben im Agent Harness sind nicht weniger Sicherheit

Ein Agent kann selbst entscheiden, welchen Beleg er als Nächstes liest. Er darf deswegen noch lange nicht selbst entscheiden, auf welche Daten er zugreifen oder was er veröffentlichen darf. Genau diese Trennung macht Freehand als Forschungsarbeit interessant: Es geht darum, **wie** das Modell eine Aufgabe löst, nicht darum, **was** es im Namen des Nutzers tun darf.

## Was die Studie verglichen hat

[Preprint v2 vom 09.12.2026, §§ 3–5 und Anhang C](https://arxiv.org/html/2612.02442v2): GPT-6-astra und Claude Opus 5.5 liefen auf fünf Benchmarks aus Terminal-, Wissenschafts-, Wissensarbeits-, Desktop- und Workflow-Aufgaben. Gemini 4 Carbon lief nur auf Terminal-Bench 4. Das ergab elf Kombinationen mit hoher Reasoning-Einstellung. Die Referenzen pro Modell waren Codex, Claude Code bzw. Gemini CLI. OpenCode 1.19.0, Pi und DeepSeek Harness wurden für die zehn Kombinationen der ersten beiden Modelle ausgewertet. Laut Paper nutzten die Harnesses festgehaltene Versionen, identische Benchmark-Umgebungen und offizielle Ergebnisprüfer. Je nach Benchmark gab es zwei bis fünf Wiederholungen.

Freehand kombiniert eine kurze Laufzeitbeschreibung, **eine Bash-Schnittstelle**, bearbeitbaren Modellkontext und eine Verbrauchsanzeige. Die Baselines werden mit ihren jeweiligen Standardvorgaben betrieben. Die Gesamtauswertung variiert damit mehrere Dinge zugleich. Die Autoren untersuchten Teile separat: In zwei Benchmarks verteuerte eine Kombination aus Codex-Prompt und Werkzeugen die Freehand-Variante; das isoliert aber keinen einzelnen Tool-Namen. Ohne selbst verwalteten Kontext änderten sich die Punktschätzungen der Scores wenig. In diesen Vergleichen waren die Unsicherheitsintervalle für einen Nachweis von Gleichwertigkeit innerhalb ±3 Punkten zu breit. Ein kleiner Unterschied ist noch kein Beweis, dass eine Änderung egal ist ([§ 5 und Anhang G, Tabellen 13/14](https://arxiv.org/html/2612.02442v2)).

Für v2 berichten die Autoren im gleich gewichteten Mittel über die elf Kombinationen **+5,1 Prozentpunkte** im Score und **45 % geringere mittlere API-Kosten pro Aufgabe** gegenüber den offiziellen Harnesses der Modellanbieter, 3,89 statt 7,14 US-Dollar. Die [Erstfassung](https://arxiv.org/abs/2612.02442v1) nannte 49 %. Der Wert ist weder die Einsparung gegenüber OpenCode noch ein Budgetversprechen für lokale Modelle. Auch die 17–62 % längeren Laufzeiten der anderen Harnesses stammen aus einem getrennten, kontrollierten Vergleich. Auf Terminal-Bench 4 lagen bei den getesteten kleineren Modellen die jeweiligen Referenz-Harnesses beim Score vorne; die Einzelbefunde sind nicht gleich stark abgesichert. Das liefert keine Grenze in Milliarden Parametern und keinen Test für ein bestimmtes lokales Qwen-Modell.

## Was im Quellcode steckt

Im [geprüften Quellstand `ee2e106f`](https://github.com/microsoft/FreeHand/tree/ee2e106f0b998cc4c8ed27fa0615e4aa757686af) lädt die [Laufzeit](https://github.com/microsoft/FreeHand/blob/ee2e106f0b998cc4c8ed27fa0615e4aa757686af/src/freehand/runtime/agent.py) den Systemprompt beim Start. Ausgewählte Änderungen an `transcript.json` gehen in die nächste Modellanfrage; bei einer Ablehnung durch die API kann die Laufzeit den letzten gültigen Stand wiederherstellen. Der [Laufzeitprompt](https://github.com/microsoft/FreeHand/blob/ee2e106f0b998cc4c8ed27fa0615e4aa757686af/src/freehand/prompt.md) beschreibt den bearbeitbaren Verlauf. Das ist weder werkzeuglos noch ein dauerhaftes, autoritatives Projektgedächtnis. Die Anzeige des Verbrauchs ist außerdem von einer durchgesetzten Obergrenze zu unterscheiden. Die Codefassung und der Code unter den Benchmarks sind nicht automatisch derselbe Stand; hier wurde kein Benchmark reproduziert.

## Was sich für OpenCode und lokale Agenten ableiten lässt

- **Strategie anpassen:** Erst messen, ob weniger generische Tool-Schemas im Prompt, kurzes Suchmaterial oder gezielt geladene Hilfen die Aufgabenerfüllung verbessern. Stark vorgegebene und freiere Abläufe sind zwei prüfbare Optionen, keine Glaubensfrage.
- **Wirkungen separat kontrollieren:** Das Modell darf einen Arbeitsschritt vorschlagen. Der Host prüft Identität, Ziel, Datengrenze, Budget und nötige Freigabe am tatsächlichen Ausführungspunkt. Schreiben, Senden und Veröffentlichen bleiben eigene, deterministisch kontrollierte Wirkungen.
- **Arbeitskontext und Systemzustand trennen:** Große Logausgaben aus dem Modellfenster entfernen und über Nachweisreferenzen bei Bedarf nachladen. Freigaben, Jobstatus und auditierbare Ergebnisse hingegen im autoritativen Speicher führen, nicht in der bearbeitbaren Historie.

Das ergänzt die Handbuchkapitel [Kontextverwaltung](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/03_Kontextverwaltung.md) und [Berechtigungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/10_Sicherheit_und_Governance/02_Berechtigungen.md). Für das OpenCodeBuch ist es ein Vergleich für die Template-Praxis: Entscheidungshilfen und Systemgrenzen getrennt erklären, ohne das Template auf Freehand umzubauen.

## Lokale Vergleichsskizze, noch nicht ausgeführt

Eine synthetische Markdown-Sammlung enthält doppelte Begriffe, widersprüchliche Dateistände und mehrere ähnlich benannte Dokumente. Der Auftrag lautet, zwei belegte Aussagen mit exakten Quellenstellen zurückzugeben. Der Auswerter prüft unabhängig Inhalt, Dateistand und Fundstelle. In Variante A sieht das Modell getrennte Werkzeuge zum Auflisten, Suchen und gezielten Lesen; in Variante B weniger Schemas für genau dieselben Leseoperationen und Ergebnisse. Keine Shell, keine Netzwerkverbindung und keine Schreibrechte in beiden Varianten. Dasselbe Modell samt Revision, Quantisierung und Kontextlimit, dieselben Dateien, Budgets, Berechtigungen und Prüfer verwenden; Reihenfolge der Varianten pro Aufgabe wechseln.

Erfassen: richtige Ergebnisse pro Aufgabe, Eingabe- und Ausgabetokens, Laufzeit, Tool-Aufrufe, Schema- und Inhaltsfehler sowie verweigerte oder tatsächlich beobachtete Nebenwirkungen. Nach dem Werkzeugvergleich separat prüfen, ob eine engere Anleitung hilft, statt beide Änderungen gleichzeitig vorzunehmen. Der gleiche Bewertungsvertrag lässt sich für einen Python- oder C#-Host verwenden; Sprache oder Framework sind nicht Teil dieses Vergleichs. **Praxischeck:** Keine Modell-, Unternehmensserver- oder Freehand-Läufe; Befunde aus Paper und Quellcode, Vergleich nur geplant.

## Arbeitsweg offenlassen, Regeln durchsetzen

[Rene Peuser, 11.12.2026](https://renepeuser.github.io/blog/2026-stop-writing-instructions-start-writing-rules/), liest Freehand als Anlass, in seinem Agent Board weniger Arbeitsschritte vorzuschreiben und mehr am Ergebnis zu prüfen. Worktrees, Sitzungen, Budgets, Tests und CodeRules will er behalten; Skills bleiben als gezielt geladene Hilfe nützlich. Das ist seine Architekturhypothese, **kein** zusätzliches Experiment und kein Nachweis, dass CodeRules die Freehand-Ergebnisse verursacht haben.

| Ebene | Beispiel für einen lokalen Coding-Agenten |
| --- | --- |
| **Anleitung oder Skill** | Bei Bedarf zeigen, wie ein passender Test geschrieben wird. Der Agent darf selbst entscheiden, ob er zuerst liest oder einen Test schreibt. |
| **Technisch erzwungene Grenze** | Der Agent Host begrenzt Laufzeit und Werkzeugrechte; ein Schreibadapter prüft das konkrete Ziel und notwendige Freigaben vor jeder Änderung. |
| **Abnahme des Ergebnisses** | CI prüft die Änderung gegen Tests und Architekturregeln. Grün belegt nur diese Prüfungen und ersetzt keine Merge-Freigabe. |

**Für lokale Modelle:** Die knappe Anleitung ist eine Variante, kein Standard, der aus dem Paper folgt. Bei identischem Modell, Kontextlimit, Berechtigungen und denselben Aufgaben gezielte Skills mit knapper Anleitung vergleichen. Neben fachlicher Eignung sowohl Gesamtzeit und Tokens als auch Wartezeit einer zweiten gleichzeitig eingereichten kurzen Anfrage messen. Keine Kontextvergrößerung oder allgemeine Shell-Freigabe daraus ableiten. Kein eigener Modell-, CI- oder Paralleltest für diesen Abschnitt ausgeführt.

## Quellen

- [Freehand v2, Volltext (09.12.2026)](https://arxiv.org/html/2612.02442v2) und [v1 zum Versionsvergleich](https://arxiv.org/abs/2612.02442v1).
- [Projektseite mit Ergebnissen und Laufzeitbeispielen](https://microsoft.github.io/FreeHand/).
- [Quellstand `ee2e106f`](https://github.com/microsoft/FreeHand/tree/ee2e106f0b998cc4c8ed27fa0615e4aa757686af) und [MIT-Codelizenz am selben Stand](https://github.com/microsoft/FreeHand/blob/ee2e106f0b998cc4c8ed27fa0615e4aa757686af/LICENSE).
- [Kontext- und Run-Budgets](kontext-und-run-budgets.md) und [Tool Calling mit kleinen Modellen](tool-calling-kleine-modelle.md).
