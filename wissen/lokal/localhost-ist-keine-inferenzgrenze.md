---
title: "Localhost garantiert weder lokale Inferenz noch einen flüchtigen Chat"
kind: guide
updated: 2026-12-24
tags: [ollama, lm-studio, local-first, dotnet, datenschutz]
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
