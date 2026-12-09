---
title: "Eine Aufgaben-ID in einer Tabelle ist noch keine Reservierung"
kind: guide
updated: 2026-12-09
tags: [agentic-ai, orchestration, idempotency, task-management, testing]
description: "Warum Vorablesen, Append und Zurücklesen Doppelstarts nicht verhindern."
---

# Eine Aufgaben-ID in einer Tabelle ist noch keine Reservierung

Ein Mensch erfasst eine Aufgabe in einer Tabelle. Ein Worker liest „Neu“, schreibt eine stabile ID und liest seine Änderung zur Kontrolle zurück. **Für die Zusammenarbeit ist das nützlich. Zwei Worker können trotzdem dieselbe Aufgabe starten.** Die ID benennt den Auftrag; erst eine atomare Reservierung legt fest, wer ihn ausführen darf.

## Fakten: Welcher Vertrag gilt beim Schreiben?

| Schnittstelle | Was dokumentiert ist | Was daraus nicht folgt |
| --- | --- | --- |
| Google Sheets API v4: [`values.append`](https://developers.google.com/workspace/sheets/api/reference/rest/v4/spreadsheets.values/append) | Fügt hinter der erkannten Tabelle eine Zeile an; die Antwort kann geschriebene Werte enthalten. | Keine Eindeutigkeitsregel für eine ID-Spalte zwischen einem vorherigen Lesen und dem Append. |
| Google Sheets API v4: [`spreadsheets.batchUpdate`](https://developers.google.com/workspace/sheets/api/reference/rest/v4/spreadsheets/batchUpdate) | Änderungen **in einem Request** werden gemeinsam angewendet. Andere Bearbeiter können den resultierenden Stand beeinflussen. Im dokumentierten Request-Body steht kein Revisionsvorbehalt. | Ein separater vorangegangener Leseaufruf wird dadurch nicht Teil derselben Operation. |
| Google Docs API v1: [`requiredRevisionId`](https://developers.google.com/workspace/docs/api/reference/rest/v1/documents/batchUpdate#WriteControl) | Bei nicht mehr aktueller erwarteter Revision wird die Bearbeitung nicht angewendet. | Diese Option gilt für Docs. Sie belegt keine entsprechende Zusage der beiden Sheets-Endpunkte und keinen Schutz für eine externe Aktion. |
| PostgreSQL 18: [`INSERT … ON CONFLICT`](https://www.postgresql.org/docs/18/sql-insert.html#SQL-ON-CONFLICT) | Ein Eindeutigkeitsconstraint kann verhindern, dass eine zweite dauerhafte Auftragszeile mit derselben ID angelegt wird. | Der Constraint schützt nicht automatisch einen Aufruf an einen anderen Dienst. |

## Kleine Ablaufprobe, kein Test gegen Google

Drei fest vorgegebene Reihenfolgen wurden in JavaScript ausgeführt. Eine Liste, ein einzelnes Statusfeld und ein Set standen für drei abstrakte Speicherverträge. Keine API-Aufrufe, keine echte Nebenläufigkeit und keine gemessenen Laufzeiten.

| Ablauf | Gezählt |
| --- | ---: |
| A und B lesen „ID fehlt“, danach hängen beide dieselbe ID an. | 2 Zeilen |
| Beide lesen „Neu“. A schreibt, liest den eigenen Status und startet. B schreibt anschließend, liest seinen Status und startet ebenfalls. | 2 Starts |
| Beide beanspruchen dieselbe ID über eine als atomar modellierte Operation. | 1 akzeptierte Reservierung |

Die zweite Zeile ist die wichtige Negativkontrolle: Ein erfolgreiches Zurücklesen kann die eigene Schreibwirkung bestätigen, schließt aber den späteren Schreibvorgang eines anderen Workers nicht aus.

## Empfehlung und Abnahme

- **Tabelle als Eingang oder Anzeige:** Nur ein zuständiger Prozess, ein ausdrücklich gesetzter Startstatus, stabile Auftrags-ID und vor einem Retry den echten Zielzustand prüfen. Die Tabelle nicht als eigenständige Garantie gegen Parallelstarts verkaufen.
- **Wenn Doppelstarts teuer sind:** Auftrag in einem dauerhaften Store mit eindeutigem Schlüssel annehmen. Aufnahme und tatsächliche Worker-Reservierung getrennt modellieren. Bei bereits vorhandener ID dieselbe Nutzlast bzw. Revision prüfen; bei Widerspruch nicht einfach das alte Ergebnis bestätigen.
- **Wenn ein externer Dienst verändert wird:** Dieselbe Operations-ID wiederverwenden, sofern der Zielvertrag sie unterstützt. Sonst nach einem Timeout die Wirkung abgleichen oder zur Klärung anhalten, statt blind erneut zu schreiben.

**Geplanter API-/Laufzeittest:** Zwei Worker an einer Barriere anhalten, nachdem beide denselben Status gelesen haben. Beide freigeben, dauerhaft angenommene Aufträge und fachliche Wirkungen getrennt zählen. Danach einmal zwischen Zielwirkung und Quittung abbrechen. Ein grüner Test muss **eine** Reservierung und nach Wiederanlauf **eine** Wirkung belegen, falls der Zielvertrag das verspricht. Die tabellengestützte Negativkontrolle muss eine Anordnung erkennen, die zu zwei Starts führt. Für Python und .NET dieselbe Barriere und Ergebnisprüfung verwenden, damit die Speichergarantie statt das SDK verglichen wird.

## Weiterführend

- [Handbuch Kap. 7.6, geprüfte Revision: Checkpoints und externe Wirkungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md)
- [Agent Loop oder Workflow: Reservierung und lesbare Empfangsquittung](workflow-checkpoints.md#quellenprobe-konfliktfreiheit-ist-keine-lesbare-empfangsquittung)

Primärquellen in der Tabelle, abgerufen am 09.12.2026.
