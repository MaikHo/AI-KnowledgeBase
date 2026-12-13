---
title: "Claude Software Factory von FLK: Erfahrung und überprüfbare Mechanik"
kind: guide
updated: 2026-12-13
tags: [agentic, factory, claude-code, workflow]
description: "Erfahrungsbericht und Quellcode getrennt lesen: schriftliche Aufträge, unabhängiger Review und ein deterministischer Watchdog."
---

# Claude Software Factory von FLK: Erfahrung und überprüfbare Mechanik

Frank Link beschreibt im [FLK-Erfahrungsbericht](https://flk-consulting.de/zusammenarbeit-mit-claude/) einen Entwicklungsprozess mit menschlicher Freigabe, Claude als Planer/Koordinator, abgegrenzten Umsetzern und neuen Prüfsitzungen. Das ist ein anderes Projekt als die [Factory in Rust](factory-rust-daemon-herdr.md).

## Was im Bericht steht, und was aus dem Code folgt

Der Autor beschreibt, dass freigegebene Arbeit und ein Rückblick zu spät ausgelöst wurden. Als Reaktion wurden Statuspflege, Zeitprüfung und Stillstandserkennung in Programme verlagert; das Modell wird für Entscheidungen geweckt. Die Zahl von 128 Arbeitsständen und die berichtete Kostenänderung von 55 % gegenüber dem Vortag sind **Eigenberichte**, keine kontrollierte Vergleichsmessung; weder Kausalität noch Übertragbarkeit folgen daraus.

**Quellenstand: 09.12.2026.** [Veröffentlichter Quellstand `6dd782c02037`](https://github.com/flkconsulting/claude-software-factory/tree/6dd782c02037e512c0c62a77a6ac8ce5f9394c94). Laut [Lizenzangaben](https://github.com/flkconsulting/claude-software-factory/blob/6dd782c02037e512c0c62a77a6ac8ce5f9394c94/README.md#license) Code MIT, Dokumentation in `docs/` CC BY 4.0, übernommener Skill separat Apache-2.0.

| Baustein | Nachweis aus dem veröffentlichten Stand |
| --- | --- |
| Lokal oder Server | [README](https://github.com/flkconsulting/claude-software-factory/blob/6dd782c02037e512c0c62a77a6ac8ce5f9394c94/README.md): A mit Claude-Code-Subagenten und Git-Worktrees; B ergänzt optional Python-`sf-status`, tmux-Stränge, Markdown-/HTML-Status und Supervisor. Die veröffentlichte Lösung ist an Claude Code angelehnt; keine Aussage über OpenCode- oder Ollama-Kompatibilität. |
| Konkreter Auftrag und Übergabe | [Delegations-Skill](https://github.com/flkconsulting/claude-software-factory/blob/6dd782c02037e512c0c62a77a6ac8ce5f9394c94/skills/delegate-work/SKILL.md) fordert schriftlichen Brief, Abhängigkeiten/Grenzen, angefordertes Modell und strukturierte Meldungen. Bei Nachfragen wird markiert, auf welchen Follow-up-Stand sich ein Status bezieht. So lässt sich ein altes `DONE` von der aktuellen Antwort unterscheiden, ohne Freitext als Freigabe zu behandeln. |
| Watchdog statt immer laufender Modellleitung | [Cron-Vorlage](https://github.com/flkconsulting/claude-software-factory/blob/6dd782c02037e512c0c62a77a6ac8ce5f9394c94/templates/server/crontab.txt) prüft in Drei-Minuten-Abständen und verwendet `flock` gegen Parallelstarts desselben Checks. [Stillstandscode](https://github.com/flkconsulting/claude-software-factory/blob/6dd782c02037e512c0c62a77a6ac8ce5f9394c94/scripts/sf_status/stall.py) meldet einen erkannten Stillstand einmal und startet nicht eigenmächtig neu. Terminalaktivität bzw. ihre Abwesenheit ist kein Nachweis fachlichen Fortschritts oder eines Fehlers. |
| Freigabe und tatsächlicher Start | [Wave-Plan](https://github.com/flkconsulting/claude-software-factory/blob/6dd782c02037e512c0c62a77a6ac8ce5f9394c94/scripts/sf_status/wave_plan.py#L34-L66) interpretiert die Freigabespalte für den Ablauf; der separate [Startguard](https://github.com/flkconsulting/claude-software-factory/blob/6dd782c02037e512c0c62a77a6ac8ce5f9394c94/scripts/sf_status/launch.py#L55-L68) prüft ID, Modell und Startdatei, nicht selbst die Wave-Freigabe. Ein Plan-Eintrag, ein zustimmendes Zitat und ein Git-Commit sind damit nicht automatisch eine an Ziel, Revision und Akteur gebundene technische Berechtigung. |
| Prüfer und Modellwahl | Ein neuer Prüfer hilft, blinde Flecken des Umsetzers zu reduzieren. [Der Modellwahl-Hook](https://github.com/flkconsulting/claude-software-factory/blob/6dd782c02037e512c0c62a77a6ac8ce5f9394c94/hooks/model_choice.py) prüft den Einsatz des Auswahlfelds; das belegt noch nicht, dass damit für jede Aufgabe das geeignete Modell gewählt wurde. Die tatsächliche Qualität am Ergebnis messen. |

## Für GitHub/GitLab und eine eigene lokale Plattform

1. **Auftrag in GitHub/GitLab**, inklusive Basisrevision, Akzeptanzkriterien und autorisierter Ziele; keine Abhängigkeit von einem langen Chat oder einer zitierten Freigabe in der Agentenanweisung.
2. **Watchdog und Status sind deterministisch.** „Prozess läuft“, „letztes beobachtetes Signal“ und „letzter fachlich validierter Fortschritt“ separat speichern. Erst dann gezielt das Modell zur Diagnose wecken. Bei ungewisser Wirkung nicht blind neu starten.
3. **Review am konkreten Head:** Kleiner isolierter Arbeitsauftrag, separate Prüfung, Tests und definierter Readback. Versionsgebundene Freigabe am tatsächlichen Merge-/Publikations-/Werkzeugpfad durchsetzen. Worktree ist noch keine Prozessisolation.
4. **Nur die Methode übernehmen.** Ein Board ist eine Sicht auf Vorgänge, keine zweite Aufgabenquelle. Modelle, Provider und Laufzeit bleiben austauschbar; das FLK-Plugin, externe Anbieter oder ein zusätzlicher Server sind keine Voraussetzung für das Muster.

Kein Plugin installiert, kein externer Dienst verwendet und kein Ablauf ausgeführt. Die Aussagen beruhen auf dem Bericht und den verlinkten Quellartefakten.

Für die Betriebsentscheidung sind [zugelassener Modellzugang, Kapazität und Stückkosten](factory-zugangswege-und-stueckkosten.md) getrennt zu prüfen. Das ist eine allgemeine Einordnung, kein Befund über die Abrechnung von FLK.

## Koordinator und Arbeiter in Claude Projects

Die [offizielle Claude-Code-Dokumentation](https://code.claude.com/docs/en/claude-projects#how-a-project-is-organized) beschreibt die neue Projects-Version als Beta: Eine laufende Unterhaltung koordiniert getrennte Thread-Sitzungen. Der Koordinator sieht ihre Rückmeldungen, nicht jeden ausgeführten Schritt. Cloud-Threads übernehmen Projektanweisungen, Repositorys, Dateien und Projektgedächtnis. Sie erhalten laut Dokumentation jedoch nicht automatisch die MCP-Server und Berechtigungsregeln aus dem Repository. Die Cloud-Umgebung und ihre freigegebenen Werkzeuge sind separat konfiguriert. Damit ist das ein Produktbeispiel für Koordination, kein Beleg dafür, dass ein Cloud-Thread dieselbe Umgebung oder dieselben Rechte wie ein lokaler Agent hat.

**Für einen eigenen Host:** Jeder Auftrag bekommt eine stabile ID, eine Version des Auftrags, die nötigen Quellen, erlaubte Werkzeuge und ein prüfbares Abnahmekriterium. Der Thread liefert eine strukturierte Rückmeldung mit Beleg und offenen Punkten. Der Host prüft diese, bevor er Projektzustand oder Freigaben ändert. Eine Zusammenfassung im Koordinator-Chat darf nicht der einzige Nachweis sein. Gemeinsame Projektregeln sind sinnvoll, gemeinsamer Vollzugriff ist es nicht.

Quellenabgleich 13.12.2026: [Projects im Claude Help Center](https://support.claude.com/en/articles/9517075-what-are-projects) und [Claude Code Projects](https://code.claude.com/docs/en/claude-projects). Beta und Anbieterbeschreibung, kein eigener Produktlauf.
