---
title: "SignalR-Reconnect ersetzt keine persistente Inbox"
kind: guide
updated: 2026-12-09
tags: [dotnet, signalr, agentic, inbox, wiederanlauf]
description: "Zustellung, fachlichen Zustand und Freigabe trennen, damit eine Agentenoberfläche nach Unterbrechungen den richtigen Stand zeigt."
---

# SignalR-Reconnect ersetzt keine persistente Inbox

Ein Agent hat einen Entwurf fertig, während der Browser geschlossen ist. Nach dem Wiederöffnen soll die Rückfrage im Arbeitsbereich stehen. Dafür muss die Anwendung die Rückfrage gespeichert haben. Ob das Browserfenster jemals ein SignalR-Ereignis empfangen hat, ist eine andere Frage.

## Was SignalR abdeckt

Stateful Reconnect hält bei einer vorübergehenden Verbindungsunterbrechung einen begrenzten Nachrichtenpuffer, bestätigt Nachrichten auf Protokollebene und kann sie beim Wiederverbinden erneut senden. Server-Endpunkt und Client müssen die Funktion ausdrücklich einschalten. Die [Microsoft-Dokumentation](https://learn.microsoft.com/en-us/aspnet/core/signalr/configuration#configure-stateful-reconnect) nennt standardmäßig 100.000 Bytes für den konfigurierbaren Puffer. Der [Quellstand ASP.NET Core 10.0.16](https://github.com/dotnet/aspnetcore/blob/v10.0.16/src/SignalR/common/Shared/MessageBuffer.cs) hält den Buffer und seine Sequenzdaten an der Verbindung, nicht in einem persistenten Nachrichtenspeicher.

Ein solcher Transport-ACK heißt daher nicht: „Mitarbeiter hat die Rückfrage gelesen“, „Fachentscheidung ist gespeichert“ oder „Meldung ist nach Prozessneustart verfügbar“. Ein Prozessneustart ist nicht bloß eine kurze Netztrennung.

## Ein kleinerer, robuster Vertrag

| Schicht | Verantwortung |
| --- | --- |
| Task-Store | Auftragszustand und Revisionsnummer fachlich speichern. Eine Rückfrage oder offene Freigabe bleibt als Zustand erhalten. |
| Outbox und Inbox | Den Auftrag und den zu versendenden Hinweis in derselben Transaktion sichern oder eine Inbox-Zeile direkt mitschreiben, wenn alles in demselben Store liegt. Bei getrenntem Relay eine stabile Meldungs-ID verwenden. |
| SignalR | Nach Speicherung einen Hinweis senden, dass sich etwas geändert hat. Keine vertraulichen Inhalte in den bloßen Weckimpuls packen. |
| Client und Fach-API | Beim Öffnen und Wiederverbinden die leseberechtigte Inbox nachladen. Doppelte Hinweise zusammenführen. Ein „gelesen“ und eine fachliche Freigabe sind eigene, getrennte Aktionen. |

Abgleich über einen kleinen Snapshot ist für eine erste Version oft einfacher als ein eigener lückenloser Event-Cursor. Bei größeren Datenmengen kann ein Cursor folgen. Dessen Reihenfolge muss dann zum Sichtbarwerden persistierter Einträge passen; eine bei Transaktionsbeginn vergebene laufende Nummer ist nicht automatisch Commit-Reihenfolge.

Eine ausstehende Rückfrage erneut zu laden bedeutet nicht, dass ihr alter Empfänger weiterhin berechtigt ist. Die API prüft beim Nachladen die aktuell gültige Berechtigung und bei der Entscheidung zusätzlich die genaue Auftrags- bzw. Freigaberevision.

## Abnahmeentwurf

1. Browser trennen, eine synthetische Rückfrage speichern, den Host neu starten. Nach dem Wiederöffnen erscheint die Rückfrage aus der Inbox, auch ohne nachträgliches Push-Ereignis.
2. Dieselbe Meldungs-ID zweimal signalisieren. Die Anzeige zeigt einen Eintrag; weder Lesestatus noch Freigabe ändern sich dadurch.
3. Projektzugriff während der Trennung entziehen. Nach Wiederverbindung liefert die API keine alten geschützten Inhalte. Ein früher heruntergeladener Inhalt lässt sich dadurch nicht rückwirkend vom Endgerät entfernen.
4. Eine ältere Rückfrage im zweiten Fenster beantworten, nachdem die Auftragsrevision geändert wurde. Die Fach-API lehnt die veraltete Entscheidung ab.

**Nachweisstand vom 09.12.2026:** Dokumentation und Quellcode gesichtet. Kein SignalR-Lauf, kein Browser- und kein Lasttest. Das getrennte [PostgreSQL-Outbox-Labor](postgresql-transactional-outbox.md) prüft die atomare Speicherung von Auftrag und ausstehender Zustellung, nicht SignalR. [Handbuch Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) und sein [SQLite-Beispiel](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) behandeln die getrennte Frage des persistenten Aufgabenstands, nicht die Browserzustellung.
