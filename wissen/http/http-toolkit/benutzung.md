---
title: "HTTP Toolkit: eine eigene Loopback-Anfrage überprüfen"
kind: guide
updated: 2026-12-10
tags: [api, http, diagnose]
---

# HTTP Toolkit: eine eigene Loopback-Anfrage überprüfen

## Labor statt Alltagsprofil

1. Starte das [Python-Labor](../../../beispiele/http-diagnose-labor/README.md). Prüfe `GET /health` zunächst direkt, ohne den Proxy. Verwende keine produktive Browser-Sitzung, keine echten Tokens und keine sensiblen Anfragen.
2. In HTTP Toolkit unter **Intercept** ein **Fresh Terminal** öffnen. Prüfe nur eine von dir gestartete Anfrage. Bei einem curl-Lauf in diesem isolierten Terminal zuerst die erhaltenen Proxywerte und eventuelle Loopback-Ausnahmen prüfen. Falls Loopback ausdrücklich ausgenommen ist, für den einzelnen synthetischen curl-Aufruf `--noproxy ""` angeben, nicht die globale Konfiguration ändern. Das Ziel bleibt `http://127.0.0.1:18779/health`.
3. Unter **View** genau diese Anfrage suchen und Methode, Ziel, 200 und JSON vergleichen. Im selben Terminal den POST aus dem Labor wiederholen; Header, JSON-Body und 401-Gegenprobe vergleichen. Zwei Requests mit gleicher URL können unterschiedlich sein, etwa wenn der Client den Content-Type weglässt.
4. Für Streaming die curl-Referenz mit `-N` benutzen und EOF, SSE-Abschluss bzw. letztes NDJSON-Objekt getrennt prüfen. Eine vollständig angezeigte Response beweist nicht, wann die ersten Bytes beim Client angekommen sind. Keine Leistungswerte aus der GUI abschreiben, ohne den Messpunkt zu benennen.

## OpenCode, Continue und Open WebUI eingrenzen

Bei **OpenCode** zuerst einen eigenen Testprozess aus einem isolierten Terminal gegen eine absichtlich konfigurierte lokale Test-URL prüfen. Bei **Continue** läuft die Modellanfrage abhängig von der Einrichtung im Prozess des Editors bzw. seiner Erweiterung; ein beliebiges Terminal umzuleiten ändert diesen Prozess nicht. Bei **Open WebUI** kann die Modellanfrage im Backend oder in dessen Container statt im Browser stattfinden. Im Container meint `127.0.0.1` den Container selbst. Testziel und tatsächlichen Prozess zuerst anhand der Produktkonfiguration und eines harmlosen Kontrollrequests identifizieren. Die generelle Unterstützung von Proxy-Variablen für einen bestimmten Client, eine Version oder einen Provider ist damit nicht bewiesen.

Bei Docker nur eigene kurzlebige Testcontainer verwenden. Der Hersteller dokumentiert die Anpassung der Umgebung beim Erstellen; bestehende Container lassen sich nicht dadurch ändern, dass man sie aus einem anderen Terminal anspricht. Für TLS erst im erlaubten isolierten Profil die passende Trust-Konfiguration klären oder bei direktem HTTP-Labor bleiben. Keine fremden Clients oder gemeinsamen Firmenprofile aufnehmen; keine Prüfung abschalten oder Pinning umgehen.

[Intercept-Seite](https://httptoolkit.com/docs/reference/intercept-page/), [Docker-Grenzen](https://httptoolkit.com/docs/guides/docker/), [OpenCode-Konfiguration](https://opencode.ai/docs/config/), [Continue-Modellanbieter](https://docs.continue.dev/customize/model-providers/overview), [Open WebUI – Ollama-Anbindung](https://docs.openwebui.com/getting-started/quick-start/starting-with-ollama/). Geprüft am 10.12.2026; keine GUI-Interception, kein TLS- und kein Docker-Lauf durchgeführt.
