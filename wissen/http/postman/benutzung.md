---
title: "Postman bedienen: GET, POST und einen Stream lesen"
kind: guide
updated: 2026-12-10
tags: [api, http, diagnose]
---

# Postman bedienen: GET, POST und einen Stream lesen

## Eine Anfrage bewusst nachbauen

1. Starte das [lokale Labor](../../../beispiele/http-diagnose-labor/README.md). Öffne in der Desktop-App einen neuen HTTP Request; für den Einstieg genügt der Lightweight Client.
2. Wähle GET und `http://127.0.0.1:18779/health`. Klicke **Send**. Erwartet: 200 und JSON mit `lab: true`.
3. Wähle POST und `http://127.0.0.1:18779/echo`. Unter **Body → raw → JSON** setze `{"message":"test"}`. Gib den Labortoken im Auth-Bereich als Bearer Token ein oder verwende einen einzelnen Authorization-Header, nicht beides. Kontrolliere `Content-Type: application/json`. Erwartet: 200; ohne Token als Gegenprobe 401.
4. In einem Workspace kannst du die Requests als Collection speichern und eine Environment-Variable `baseUrl` verwenden; der Request lautet dann `{{baseUrl}}/echo`. Echte Geheimnisse nur gemäß lokaler Freigabe und dokumentiertem Vault-Modus hinterlegen, nie in einem exportierten JSON oder Screenshot. [Postman Vault](https://learning.postman.com/docs/use/postman-vault/postman-vault-secrets).

## Stream und Antwort prüfen

Sende mit denselben Headern an `/api/chat` bzw. `/v1/chat/completions`, diesmal mit `{"stream":true}`. Vergleiche den Medientyp und den Abschlussmarker mit der curl-Referenz im Labor. Postman dokumentiert die SSE-Anzeige; ob eine konkrete Version NDJSON-Zeilen bereits einzeln sichtbar macht, nicht aus einem einzigen fertig gerenderten Body ableiten. Eine in Postman angezeigte Antwortzeit ist keine Ollama-Ausführungsdauer. Für echte Modellserver vergleiche [Endpunkte und Messgrenzen](../einstieg.md#modellserver-und-streams-unterscheiden).

Offizielle Quellen: [Requests schicken](https://learning.postman.com/docs/use/send-requests/create-requests/requests/), [Antworten und SSE](https://learning.postman.com/docs/use/send-requests/response-data/responses/). Geprüft am 10.12.2026; GUI-Ablauf dokumentiert, nicht lokal ausgeführt.
