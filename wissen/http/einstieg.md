---
title: "API- und HTTP-Diagnose: Welches Werkzeug hilft wann?"
kind: guide
updated: 2026-12-10
tags: [api, http, diagnose]
---

# API- und HTTP-Diagnose: Welches Werkzeug hilft wann?

## Anfragen wiederholen oder einen laufenden Client beobachten?

| Frage | Werkzeug | Wichtige Grenze |
| --- | --- | --- |
| Welche Antwort liefert diese von mir gebaute Anfrage? | [Postman](postman/README.md) | Desktop ohne Konto und ein synchronisierter Workspace sind unterschiedliche Betriebsarten. |
| Wie lege ich wiederholbare Anfragen in Git ab? | [Bruno](bruno/README.md) | Nicht jedes importierte Skript oder jede Collection läuft unverändert. |
| Was sendet meine eigene Anwendung wirklich? | [HTTP Toolkit](http-toolkit/README.md) | Siehst du nur, wenn der konkrete Prozess über den Proxy läuft und ihm für TLS vertraut. |

Ein API-Client erzeugt eine Anfrage. Ein lokaler Debugging-Proxy beobachtet eine bereits vorhandene Anfrage des eigenen Testclients. Derselbe Statuscode in beiden Werkzeugen beweist noch nicht gleiche Header, Ziel-URL oder Payload.

## Gemeinsame Gegenprobe ohne Modellserver

Das [Loopback-Labor](../../beispiele/http-diagnose-labor/README.md) liefert reproduzierbare JSON-, NDJSON- und SSE-Antworten. Starte zuerst Python, prüfe dann mit dem dortigen curl-Beispiel und wiederhole erst danach die Anfrage in einem GUI-Werkzeug. Für POST verwende nur den synthetischen Header `Authorization: Bearer demo-only`; ohne ihn liefert das Labor 401.

## Modellserver und Streams unterscheiden

- **Ollama nativ:** JSON pro Zeile, typischer Medientyp `application/x-ndjson`. Bei einem laufenden eigenen Testserver liefert `/api/tags` die verfügbaren Modell-IDs. Bei `POST /api/chat` mit `stream: true` prüfst du den Abschlussdatensatz getrennt von den vorherigen Textstücken. `eval_count` und `eval_duration` im Schlussobjekt sind Serverwerte; die Dauer ist in Nanosekunden und keine Gesamtzeit am Client. [Ollama Streaming](https://docs.ollama.com/api/streaming), [Chat-API](https://docs.ollama.com/api/chat).
- **OpenAI-kompatibel:** `POST /v1/chat/completions` mit `stream: true` prüfen; SSE-Ereignisse sind nicht dasselbe wie TCP-Pakete oder NDJSON-Zeilen. Mit `GET /v1/models` zuerst die echte Modell-ID am verwendeten Server lesen. Tool-Argumente können über mehrere Ereignisse verteilt sein; erst zusammensetzen, dann syntaktisch und fachlich prüfen. `usage` nur auswerten, wenn der konkrete Server und Request sie liefern. [Ollama-Kompatibilität](https://docs.ollama.com/api/openai-compatibility), [LM Studio: Endpunkte](https://lmstudio.ai/docs/developer/openai-compat), [LM Studio: Tools](https://lmstudio.ai/docs/developer/openai-compat/tools).
- **LM Studio nativ:** Die native `/api/v1/chat`-Route und die kompatiblen Endpunkte haben unterschiedliche Ereignisse. Erwartete Abschlussmarker pro Route prüfen, nicht von Chat Completions auf Responses übertragen. [LM Studio REST API](https://lmstudio.ai/docs/developer/rest).

## Was du festhalten solltest

Route und Modell-ID, Status und Medientyp, ob der erste sichtbare Text eingetroffen ist, ob der geregelte Abschluss eingetroffen ist, gemeldete Tokenzahlen und tatsächlich verstrichene Client-Zeit getrennt notieren. Bei Tools zusätzlich die zugehörige ID und vollständige Argumente prüfen. Rohtranskripte, Cookies, Tokens, private Hosts und interne Prompts gehören nicht in Git, Tickets oder Exporte. Das Labor prüft die Form des Datenstroms; die Zeiten und Tokenzahlen sind künstliche Testdaten, kein Benchmark.

**Prüfstand 10.12.2026:** Primärdokumentation der Werkzeuge und Modellserver gesichtet. Lokaler Referenztest siehe Labor; keine GUI-Installation, keine Modellinferenz und kein Produktionsmitschnitt als getestet ausgewiesen.
