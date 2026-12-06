---
title: "Vibe Coding oder Agentic Software Engineering? Der Unterschied beginnt bei der Abnahme"
kind: guide
updated: 2026-12-06
tags: [agentic-ai, coding-agents, vibe-coding, software-engineering, tests]
---

# Vibe Coding oder Agentic Software Engineering? Der Unterschied beginnt bei der Abnahme

Ein Agent baut einen CSV-Import. Du ziehst deine Beispieldatei hinein, die Vorschau sieht gut aus, und der Build ist grün. Würdest du den Import Kunden geben? Die unangenehme Frage ist nicht, wer den Code geschrieben hat. Sie lautet: **Wie weißt du, dass er auch mit einer Datei funktioniert, die du ihm noch nicht gezeigt hast?**

## Zwei Arten, dieselbe Aufgabe anzugehen

**Vibe Coding:** Du beschreibst das Ergebnis und steuerst vor allem über Ausprobieren. Sieht etwas falsch aus, lässt du den Agenten nachbessern. Der so entstandene Code kann ordentlich sein. Entscheidend ist, dass du den Prototyp danach beurteilst, ob er sich für den Zweck richtig anfühlt, nicht danach, ob der relevante Umgang mit Fehlern und Randfällen belegt ist. Für eine wegwerfbare UI-Skizze oder einen Test mit künstlichen Daten kann das genau richtig sein.

**Agentic Software Engineering:** Der Agent darf eigenständig im Repository suchen, Code ändern und Tests laufen lassen. Du legst aber fest, **was richtig heißt**, was er verändern darf und wessen Freigabe zur Übernahme nötig ist. Beim Import etwa: Kommas, Anführungszeichen und Zeilenumbrüche innerhalb eines Feldes erhalten. Keine echten Kundendaten in der Fixture. Der Agent liefert einen Diff und Nachweise; ein unabhängiger Test und das Review entscheiden über den Merge.

Beides kann dasselbe Modell, dieselbe IDE und dieselbe Chatoberfläche verwenden. Umgekehrt ist selbst ein Agent, der lange arbeitet und einen PR öffnet, ohne belastbare Abnahme noch kein verlässlicher Lieferprozess.

## Das eine Komma, das die grüne Demo nicht geprüft hat

Im [C#-Mini-Labor](../../beispiele/csv-abnahme/Program.cs) vergleichen wir zwei **handgeschriebene** Implementierungen. Die erste zerlegt eine Zeile mit `Split(',')`. Bei `42,rot` klappt das. Bei `42,"rot, blau"` erzeugt sie drei statt zwei Felder. Ein vorhandener .NET-Parser verarbeitet in der Stichprobe auch doppelte Anführungszeichen und einen Zeilenumbruch innerhalb des Feldes.

Der kurze Fall war also bei **beiden** grün. Erst die drei gezielt gewählten Fälle trennen die Ansätze: **1/4** gegen **4/4**. Das ist kein Vergleich von Menschen und KI und auch keine generelle Freigabe des Parsers. Es zeigt, wie leicht eine gut aussehende Demo einen konkreten Defekt überdeckt. Die genaue Versuchsanordnung steht in den [technischen Grundlagen](vibe-coding-agentic-engineering-grundlagen.md#mini-labor-warum-ein-grüner-smoke-test-nicht-reicht).

## Wann ich welchen Weg wählen würde

- **Prototyp:** Im Scratch-Branch ausprobieren. Synthetische Daten verwenden, keine Geheimnisse oder Produktionsrechte, und den Wegwerfstatus offen benennen.
- **Änderung für andere:** Mindestens ein kleines Issue mit beobachtbaren Kriterien, ein isolierter Branch, überprüfbare Tests und ein Review des konkreten Commits. Für eine kleine Änderung reicht oft ein einzelner Agent. Ein Orchestrator ist dafür nicht Pflicht.
- **Übergang:** Einen brauchbaren Prototyp nicht wegwerfen, aber auch nicht ungeprüft mergen. Schnittstellen und Fehlerfälle aufschreiben, fehlende Tests ergänzen und ab dann so behandeln wie jeden anderen Produktcode.

**Faustregel:** Wenn ein falsches Ergebnis Geld, Daten oder Zeit anderer Menschen kostet, reicht „Das sah im Chat gut aus“ nicht. Der Agent kann die Arbeit übernehmen. Die Kriterien und die Verantwortung bleiben bei dir.

## Begriffe und Quellen

Andrej Karpathy beschreibt in seinem [Rückblick auf Vibe Coding und Agentic Engineering](https://x.com/karpathy/status/2019137879310836075) den Unterschied zwischen frühem Experimentieren und der Arbeit mit mehr Aufsicht. Das ist der Sprachgebrauch eines Autors, keine formale Definition. Die operative Abgrenzung und die Prüfschritte in dieser Notiz sind unsere Einordnung. [SWE-agent](https://arxiv.org/abs/2405.15793v3) zeigt an einem konkreten Forschungssystem, warum die Schnittstelle für Suche, Editieren und Testausführung eine eigene Rolle spielt.
