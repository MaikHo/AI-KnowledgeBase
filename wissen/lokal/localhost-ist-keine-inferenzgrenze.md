---
title: "Localhost garantiert weder lokale Inferenz noch einen flüchtigen Chat"
kind: guide
updated: 2026-12-09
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
