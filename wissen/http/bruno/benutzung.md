---
title: "Bruno bedienen: lokale Collection und JSON-Checks"
kind: guide
updated: 2026-12-10
tags: [api, http, diagnose]
---

# Bruno bedienen: lokale Collection und JSON-Checks

## Collection im lokalen Arbeitsordner

1. Starte das [Loopback-Labor](../../../beispiele/http-diagnose-labor/README.md). Lege in Bruno eine neue Collection in einem leeren Ordner an. Speichere eine lokale Environment-Variable `baseUrl` mit dem tatsächlich ausgegebenen Loopback-Ziel.
2. Neuer HTTP Request `GET {{baseUrl}}/health`. Prüfe, dass die gewählte Umgebung auf den lokalen Rechner zeigt. **Send** soll 200 und `lab: true` liefern.
3. Neuer HTTP Request `POST {{baseUrl}}/echo`: JSON Body `{"message":"test"}`, JSON-Content-Type und synthetischer Bearer `demo-only`. Erwartet: 200, `accepted: true`, `fields: ["message"]`. Ohne Auth-Header muss das Labor 401 liefern.
4. Auf Status und JSON-Felder prüfen, nicht auf den gesamten schön formatierten Body. Erst wenn die Anfragen und ihr Ziel lokal geprüft sind, aus dem Collection-Ordner `bru run` verwenden. Eine Umgebung kannst du z. B. als `bru run --env Local` auswählen, wenn sie genauso angelegt wurde. Kontrolliere anschließend den Git-Diff; Versionskontrolle speichert die Quelle, nicht beliebige Laufdaten.

## Streaming nicht aus einem GUI-Tab ableiten

Für das Labor die beiden POST-Anfragen mit `{"stream":true}` nachbauen und mit der curl-Referenz vergleichen. Die laufende Anzeige und das korrekte Erkennen des Ende-Signals getrennt prüfen. Für den hier geprüften Quellenstand wird weder eine bestimmte Bruno-SSE-Ansicht noch eine zeitnahe NDJSON-Darstellung als nachgewiesen behauptet. Bei echten Zugangsdaten keine Tokenwerte in Collection-Dateien, Konsolenausgaben oder CI-Artefakte übernehmen. [Bruno-Dokumentation](https://docs.usebruno.com/), [CLI-Referenz](https://docs.usebruno.com/bru-cli/overview), [Modell-Endpunkte](../einstieg.md#modellserver-und-streams-unterscheiden).

Stand 10.12.2026, GUI- und CLI-Schritte dokumentiert, nicht in Bruno ausgeführt.
