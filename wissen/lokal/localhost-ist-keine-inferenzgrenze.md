---
title: "Localhost garantiert weder lokale Inferenz noch einen flüchtigen Chat"
kind: guide
updated: 2026-12-29
tags: [ollama, lm-studio, basalt, local-first, dotnet, datenschutz]
description: "Zieladresse, Inferenzort und serverseitigen Chatverlauf getrennt prüfen."
---

# Localhost garantiert weder lokale Inferenz noch einen flüchtigen Chat

Eine Anwendung sendet jeden Prompt an `127.0.0.1`. Das beantwortet nur die Frage, **wo der HTTP-Aufruf zuerst ankommt**. Der lokale Dienst kann je nach Produkt und Konfiguration trotzdem an ein externes Modell weiterleiten oder einen Verlauf speichern.

| Frage | Was die Anwendung prüfen kann | Was der Test nicht beweist |
| --- | --- | --- |
| Geht der Request an den gewählten lokalen Endpunkt? | Numerische Loopback-Adresse, bewusst gewähltes Profil, deaktivierte Proxy-/Redirect-Pfade, feste Endpunkte. | Welcher Prozess tatsächlich antwortet oder wohin er selbst verbindet. |
| Führt Ollama das Modell auf diesem Rechner aus? | Nur ausdrücklich gewählte Modelle; bekannte Remote-Metadaten vor dem Prompt ablehnen. Beim vertrauenswürdigen Testdienst Cloud-Funktionen ausdrücklich abschalten und die Einstellung nach dem Neustart im Log prüfen. | Dass jeder beliebige lokale Dienst wahrheitsgemäße Metadaten liefert. |
| Speichert LM Studio einen fortsetzbaren API-Chat? | Bei der **nativen** `POST /api/v1/chat`-API bewusst `store: false` mitsenden, wenn kein fortsetzbarer Verlauf gewünscht ist. `store` ist laut Referenz standardmäßig `true`. | Dass damit alle Serverlogs, Telemetrie oder sonstigen Aufzeichnungen ausgeschaltet sind. |

Primärquellen, geprüft am 09.12.2026: [Ollama Cloud über lokale API](https://docs.ollama.com/cloud), [Ollama Cloud-Funktionen deaktivieren](https://docs.ollama.com/faq#how-do-i-disable-ollamas-cloud-features), [LM Studio: Chat-Request und response_id](https://lmstudio.ai/docs/developer/rest/chat). Nicht von dem LM-Studio-Vertrag auf andere API-Pfade oder Anbieter schließen.

## Drei getrennte Abnahmen

1. **Transport:** Status und Modellauswahl ohne Prompt. Für einen freigegebenen Modelltest muss der Stream Text und ein ausdrückliches Ende liefern. Ein abrupter Verbindungsabbruch ist kein erfolgreicher Abschluss.
2. **Ausführungsort:** Ein synthetischer Remote-/Unklar-Fall darf keinen prompttragenden Request auslösen. Für eine reale Positivprobe die Cloud-Funktionen am Testdienst abschalten. Wenn die Ausführungsumgebung besonders sensibel ist, gelten zusätzliche Betriebs- und Netzgrenzen; der Adapter allein kann sie nicht beweisen.
3. **Verlauf:** Den identischen synthetischen Test einmal im dokumentierten Standard und einmal explizit ohne Chat-Speicherung durchführen. Request und Antwort vergleichen, insbesondere die fortsetzbare `response_id`. Das ist ein eigener Test, weder ein Streaming- noch ein Logging-Nachweis.

**Praktischer Beleg:** Im [öffentlichen B-Studio-Adapter-Smoke](https://github.com/MaikHo/MaiksB-Studio/pull/139#issuecomment-7560607174) wurden Ollama und LM Studio mit derselben kleinen GGUF-Datei auf einer Linux-CPU tatsächlich geprüft. Beide lieferten Text und einen Abschluss; Ollamas Log bestätigte die abgeschalteten Cloud-Funktionen. Der LM-Studio-Vergleich für Chat-Speicherung und `response_id` ist in dieser Notiz **ein Abnahmeentwurf**, kein ausgeführter Test.


## Praxisprobe: Numerische Adresse vor der URI-Normalisierung prüfen

Ein explizites Verbindungsprofil sollte nicht nur den **normalisierten** Host mit einer Liste vergleichen, wenn es dem Benutzer ausschließlich kanonische IP-Literale erlaubt. `Uri` und `IPAddress.TryParse` in .NET akzeptieren auch historische IPv4-Schreibweisen; Python `ipaddress.IPv4Address` lehnt diese ab. Der URL-Parser `urllib.parse.urlsplit` hingegen zerlegt nur die URL und ist keine IP-Validierung.

| Separates Host-Feld | Normalisierte .NET-IPv4 | Python IPv4Address | Striktes IPv4-Profil (beide) |
| --- | --- | --- | --- |
| `127.0.0.1` | 127.0.0.1 | gültig | zulässig |
| `127.1`, `2130706433`, `0x7f000001` | 127.0.0.1 | abgelehnt | abgelehnt |
| `0177.0.0.1`, `127.0.00.1` | 127.0.0.1 | abgelehnt | abgelehnt |
| `192.168.1.1` | 192.168.1.1 | gültig | zulässig |
| `192.168.01.1` | 192.168.1.1 | abgelehnt | abgelehnt |
| `localhost`, `[::1]`, `[::ffff:127.0.0.1]` | kein IPv4-Literal | abgelehnt | abgelehnt |

**Konkrete Empfehlung:** Für ein bewusst IPv4-only ausgelegtes Profil das rohe, unveränderte Adressfeld separat von Schema, Port und Pfad einlesen. Nur die IPv4-Adressfamilie akzeptieren und den Originaltext ordinal mit der kanonischen IPv4-Schreibweise vergleichen; erst danach das Ziel aus den getrennt validierten Feldern konstruieren. Nicht erst die bereits normalisierte `Uri.Host`/ `IdnHost` auf die Schreibweise prüfen. IPv6 und IPv4-mapped IPv6 benötigen einen eigenen dokumentierten Vertrag; die IPv4-Regel nicht unverändert darauf anwenden. Eine gültige Schreibweise ist noch keine Freigabe: die ausdrücklich gewählte Adresse, der erlaubte Port, das Socket-Ziel, Proxy-/Redirect-Regeln und die Ausführungs-/Aufbewahrungspolitik bleiben getrennte Prüfungen.

[Reproduktionsprobe C# und Python](https://github.com/MaikHo/AI-KnowledgeBase/tree/main/beispiele/endpoint-ipv4-vertrag): 24.12.2026 unter Linux mit .NET SDK 10.0.404 und CPython 3.12.16 ausgeführt (je elf synthetische Fälle). Es wurden ausschließlich Zeichenketten geparst, keine DNS-Abfragen, Netzwerkzugriffe, Modellaufrufe oder Prüfungen eines konkreten Adapters durchgeführt. Die Probe belegt Unterschiede der Parser und die vorgeschlagene enge IPv4-Regel, nicht einen bereits eingetretenen Zugriffs- oder Datenschutzfehler.

Primärquellen zur Parser-Implementierung: [.NET 10.0.0: IPv4AddressHelper, nicht kanonische Adressen](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/Common/src/System/Net/IPv4AddressHelper.Common.cs#L213-L255), [.NET 10.0.0: IPAddressParser](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Net.Primitives/src/System/Net/IPAddressParser.cs#L24-L40), [CPython 3.12.16: _parse_octet](https://github.com/python/cpython/blob/v3.12.16/Lib/ipaddress.py#L1214-L1245). Der .NET-Quellstand erklärt den Mechanismus; die Laufzeitmessung erfolgte mit dem oben genannten SDK.


## Basalt 0.12.0: Zwei Listener sind keine zwei Benutzerrollen

Beim Anschluss eines lokalen Inferenzservers an einen Coding-Agenten oder Web-Client muss man mindestens drei Dinge auseinanderhalten: welche Netzwerkadresse erreichbar ist, welche HTTP-Routen ein Listener anbietet und wer sie benutzen darf. Das nachfolgende Beispiel ist der [geprüfte Basalt-Release v0.12.0](https://github.com/jesdga95/basalt/tree/09a63c28966a905ba28752d74fd99a7ce970c961), nicht die Konfiguration eines bestehenden Servers.

- **Bindung:** Laut [Konfigurationsreferenz](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/docs/configuration/index.md) ist `host` standardmäßig `127.0.0.1`. Ohne `web-port` bedient ein Listener beide Oberflächen. Wird ein eigener Web-Port konfiguriert, ist dessen Standardadresse ebenfalls Loopback; `web-host` erfordert einen Web-Port und dieser muss vom API-Port abweichen ([Startprüfung](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/serve/server.py#L129-L142)).
- **Routen:** Die [Handler-Trennung](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/serve/handler.py#L109-L131) beschränkt Verwaltungs-/Monitoring-Routen auf den Web-Listener, Client-APIs und Metriken auf den API-Listener; Health und OpenAPI-Dokumentation sind auf beiden vorgesehen. Ein 404 der falschen Oberfläche ist kein Authentifizierungsfehler.
- **Authentifizierung:** Der gleiche konfigurierte API-Key gilt für beide Listener. Laut [Originalcode](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/serve/handler.py#L444-L452) werden dokumentierte Bearer- bzw. x-api-key-Header geprüft; ohne Key-Konfiguration ist diese Prüfung nicht wirksam. Die Konfigurationsreferenz sieht ausschließlich die Kommandozeilenoption `api-key` **oder** `api-key-file` vor, keine Ablage im JSON-Konfigurationsfile. Bevorzuge eine separat zugriffsgeschützte Schlüsseldokumentation bzw. -datei; keine Geheimnisse in Logs oder Repositorys. Ein gemeinsamer Key ist keine Benutzer-, Rollen-, Standort- oder Mandantenidentität.
- **Browsergrenze:** `OPTIONS` benötigt im [geprüften Handler](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/serve/handler.py#L341-L373) keinen Key. Ob ein Browser eine Herkunft verwenden darf, hängt vom passenden CORS-Header ab, nicht von HTTP 204 allein. Host-/Origin-Schutz und Key-Prüfung sind verschiedene Mechanismen, und ein SDK ohne Origin-Header ist kein Browser. Ohne Key ist der Server deshalb nicht durch CORS authentifiziert. Die [Originaltests zu Host und Origin](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/serve/tests/test_security.py#L227-L287) prüfen beide Varianten explizit.

**Eigene ausgeführte Loopback-Matrix:** Je Statuspaar zuerst ohne, dann mit dem synthetischen Testkey, zwei getrennte Listener. Keine echten Prompts oder Daten.

| Route | API-Listener | Web-Listener |
| --- | --- | --- |
| `/` | 404 / 404 | 200 / 200 |
| `/health` | 200 / 200 | 200 / 200 |
| `/openapi.json` | 200 / 200 | 200 / 200 |
| `/v1/models` | 401 / 200 | 404 / 404 |
| `/metrics` | 401 / 200 | 404 / 404 |
| `/status` | 404 / 404 | 401 / 200 |
| `/api/monitor` | 404 / 404 | 401 / 200 |

Beim Preflight am API-Port antworten beide geprüften Fälle 204. Nur die vorgesehene Web-Herkunft erhielt den passenden Access-Control-Allow-Origin-Header; die nicht freigegebene Herkunft erhielt ihn nicht. Damit beweist Health 200 weder Zugang zur Modell-API noch ein betriebsbereites Zielmodell, und ein öffentlich erreichbares OpenAPI-Dokument ist keine erteilte API-Freigabe.

**Prüfumfang 29.12.2026:** [Ausführbarer eigener Prüfsatz mit Resultat](../../beispiele/basalt-listener-boundary/README.md), 30 HTTP-Beobachtungen pro Lauf, zwei bytegleiche Ausgaben. Zudem [offizielle Split-Listener- und Parser-Tests](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/serve/tests/test_serve_split.py) und vier gezielte Security-Originaltests zweimal 18/18 tatsächlich ausgeführt (Python 3.12.16/Linux x64, uv.lock). Sie verwenden tatsächliche TCP-Verbindungen zu Loopback und einen CPU-Mock, kein echtes Modell. Sechs implementierungs-/testrelevante Blobs und uv.lock stimmen mit dem gepinnten Original überein. Kein echter LAN-Server, keine TLS-/Proxy-/Berechtigungsrollen-, Modell-/Log- oder Lastabnahme.

**Anbieterübergreifende Konsequenz:** Ollama dokumentiert für die [lokale OpenAI-kompatible API](https://docs.ollama.com/api/openai-chat-completions), dass kein API-Key erforderlich ist, im Unterschied zur Cloud. LM Studio bietet laut [offizieller Authentifizierungsdoku](https://lmstudio.ai/docs/developer/core/authentication) optional aktivierte, differenzierbare API-Tokens; seine [Servereinstellungen](https://lmstudio.ai/docs/developer/core/server/settings) behandeln Netzwerkbindung, Authentifizierung und MCP-Integrationen getrennt. Das sind Anbieterangaben, keine ausgeführten Produktvergleiche. Eine OpenAI-kompatible Base-URL oder ein im Client ausgefülltes Key-Feld belegt also nicht, dass der konkrete Server den Schlüssel erzwingt.

Für ein Mehrbenutzer-LAN zuerst Loopback bzw. ausschließlich das ausdrücklich kontrollierte Netz, TLS und authentifizierten Zugang festlegen, Verwaltungsoberfläche nicht unnötig exponieren, Berechtigungsprüfung am Gateway/Host pro Benutzer und Operation einrichten. Split-Ports sind dabei eine sinnvolle Oberflächenbegrenzung, jedoch kein Nachweis getrennten Speichers, Logs, RAG-Freigaben, Isolation oder ausschließlich lokaler Inferenz. Abnahme mit synthetischen Requests je erlaubter und verweigerter Rolle am tatsächlichen Ziel-API-Pfad; Health, Katalog, Monitoring, Browserzugriff, Datenweitergabe und echte Modellantwort separat verifizieren. [Handbuch 2.6 Provider und APIs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md) trennt Authentifizierungsfehler bereits von temporären Last-/Netzfehlern; keine Änderung notwendig. Kein automatischer Retry bei 401.
