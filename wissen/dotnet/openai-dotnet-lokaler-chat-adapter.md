---
title: "openai-dotnet: Lokaler Chat-Adapter mit explizitem Fehlervertrag"
kind: guide
updated: 2027-01-01
tags: [openai, dotnet, csharp, ollama, lm-studio, streaming]
---

# openai-dotnet: Lokaler Chat-Adapter mit explizitem Fehlervertrag

Der offizielle .NET-Client ist der direkte C#-Kandidat, wenn der **konkret benötigte** Teil der OpenAI-API zum Modellserver passt. Für einen eigenen Agenten ist er ein typisierter **Infrastrukturadapter**, kein Agentenframework. Klein anfangen: ein Client für den bestätigten lokalen Chat-Endpunkt, stabile Anwendungs-DTOs, keine Server-spezifischen Response-IDs in Domänenobjekten und keine automatische Cloud-Ausweichroute. Native Ollama- oder LM-Studio-Schnittstellen separat anbinden, wenn sie einen nachgewiesenen Vorteil liefern.

Geprüft am 09.12.2026: [OpenAI_2.15.0](https://github.com/openai/openai-dotnet/releases/tag/OpenAI_2.15.0) vom 05.11.2026, Commit `df2ac26b0f46`, [MIT](https://github.com/openai/openai-dotnet/blob/df2ac26b0f466aa022d5418833cdf70d86cfd40a/LICENSE). Das war zunächst der geprüfte stabile GitHub-Release; die nachstehende SDK-Gegenprobe vom 01.01.2027 verwendet nun auch das tatsächliche NuGet-Paket.

## LM Studio: Sitzungs-ID ist keine Auftrags-ID

LM Studio dokumentiert mehrere Verträge. Beim nativen [`POST /api/v1/chat`](https://lmstudio.ai/docs/developer/rest/chat) ist die [serverseitige Gesprächsfortsetzung](https://lmstudio.ai/docs/developer/rest/stateful-chats) standardmäßig aktiv. Der Server liefert `response_id`; ein Folgeaufruf referenziert sie mit `previous_response_id`. Für einen neuen Einmalaufruf ohne Fortsetzung dokumentiert LM Studio `store: false`; dieser liefert keine `response_id`. In der separat dokumentierten kompatiblen [`POST /v1/responses`-Route](https://lmstudio.ai/docs/developer/openai-compat/responses) stammt der Folgezeiger dagegen aus `id`. Das ist weder derselbe Response-Vertrag wie im nativen Chat noch die `/v1/chat/completions`-Route des folgenden C#-Beispiels.

**Folge für einen Agent Host:** Ein Provider-Zeiger kann helfen, ein Gespräch fortzusetzen. Der Host hält Auftrags-ID, Phase, Rechte und tatsächlich beobachtete Wirkungen getrennt. Weder ein Modellwechsel noch ein Prozessneustart dürfen den Fachauftrag allein aufgrund einer alten Provider-ID als fortsetzbar oder beendet markieren. Die geprüfte Doku belegt hier weder ID-Portabilität zwischen den Routen noch Lebensdauer oder Wiederanlauf nach einem Serverneustart. `store: false` ist für diesen Chat-Vertrag dokumentiert, kein Nachweis dafür, dass keine Betriebslogs oder sonstigen Daten vorhanden sind. [Handbuch zur Trennung von Provider und Client](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md).

**Nachprüfung 14.12.2026: Fortsetzungszeiger zeigen auf einen Antwortpunkt.** Die [native LM-Studio-Dokumentation](https://lmstudio.ai/docs/developer/rest/stateful-chats#how-it-works) beschreibt ausdrücklich, dass man mit einer früheren `response_id` einen neuen Gesprächszweig beginnen kann. Der Zeiger steht daher nicht für „den neuesten Stand des Auftrags“. Legt der Host zwei Entwürfe auf Basis derselben Antwort an, muss er für eine spätere Fortsetzung die jeweilige Variante und deren Ergebnis-ID zuordnen. In der [OpenAI-kompatiblen Responses-Dokumentation](https://lmstudio.ai/docs/developer/openai-compat/responses) bedeutet `previous_response_id` einen Zeiger aus `id`; dieser Abschnitt bestätigt keine identische Verzweigungs- oder Wiederanlaufgarantie für beide Routen. Auch die Endereignisse sind getrennt zu behandeln: Der kompatible Stream dokumentiert `response.completed`, der native Stream `chat.end`. Abnahmevorschlag mit fiktiven Antworten: Ein Host hält Zweige A und B und setzt A mit dem letzten Zeiger von A fort, selbst wenn B zuletzt eine Antwort geliefert hat. Nur die Doku geprüft; kein SDK-, Anbieter- oder Parallelitätstest.

**Nativer Streaming-Pfad:** Die [LM-Studio-Ereignisreferenz](https://lmstudio.ai/docs/developer/rest/streaming-events#chatend) zeigt bei `chat.start` die Modellinstanz, nicht den Fortsetzungszeiger. Der optionale Zeiger liegt im aggregierten `chat.end` unter `result.response_id`. Laut [Fehlerbeschreibung](https://lmstudio.ai/docs/developer/rest/streaming-events#error) kann auf `error` noch ein `chat.end` mit dem bereits erzeugten Teilresultat folgen. Deshalb den Fehler beim Parsen festhalten: Ein Endereignis mit Nutztext setzt weder den Fehler zurück noch bescheinigt es Erfolg. Ein Stream, der vor dem Ende abbricht, liefert dem Client keinen bestätigten Gesamtzustand; daraus folgt nicht, dass serverseitig nichts verarbeitet wurde.

**Gemeinsamer Prüfentwurf für C# und Python:** Je Endpoint den dokumentierten ID-Namen separat prüfen. Einen nativen synthetischen Erstaufruf mit `store: false` auf fehlenden Folgezeiger prüfen und einen unbekannten Folgezeiger als nicht fortsetzbaren Provider-Zustand behandeln. Für den nativen Stream drei Fixtures getrennt prüfen: vollständiges `chat.end` mit optionaler ID, `error` gefolgt von `chat.end` mit Teiltext und Verbindungsende ohne `chat.end`. Keinen automatischen Wechsel der Route oder doppelte Fachwirkung auslösen. Herstellerdokumentation, geprüft am 11.12.2026; kein Serveraufruf oder Neustart ausgeführt.

## Was der Quellcode für den Adapter zeigt

- [OpenAIClientOptions](https://github.com/openai/openai-dotnet/blob/df2ac26b0f466aa022d5418833cdf70d86cfd40a/OpenAI/src/Custom/OpenAIClientOptions.cs#L11-L30) nimmt `Endpoint` auf und erbt Pipeline-Optionen. [ChatClient](https://github.com/openai/openai-dotnet/blob/df2ac26b0f466aa022d5418833cdf70d86cfd40a/OpenAI/src/Custom/Chat/ChatClient.cs#L84-L96) übernimmt die konfigurierte Adresse; der [generierte REST-Code](https://github.com/openai/openai-dotnet/blob/df2ac26b0f466aa022d5418833cdf70d86cfd40a/OpenAI/src/Generated/ChatClient.RestClient.cs#L58-L70) hängt `/chat/completions` an. Also die API-Basis wie `http://127.0.0.1:11434/v1/` übergeben, nicht die schon vollständige Aktions-URL. Keine fehlende Konfiguration in einen Standardendpunkt umfallen lassen.
- Die [.NET-README](https://github.com/openai/openai-dotnet/blob/df2ac26b0f466aa022d5418833cdf70d86cfd40a/README.md#automatically-retrying-errors) nennt bis zu **drei zusätzliche** Versuche für 408, 429, 500, 502, 503 und 504. [Python in der separat geprüften Version](../lokal/openai-python-lokale-api-vertraege.md) hat dagegen zwei zusätzliche Versuche und andere Statusregeln. Vor Messung oder Produktivbetrieb die Aufrufe je logischem Auftrag zählen; nicht denselben Vorgang durch SDK, Adapter und Orchestrator unabhängig erneut senden.
- [StreamingChatCompletionUpdate](https://github.com/openai/openai-dotnet/blob/df2ac26b0f466aa022d5418833cdf70d86cfd40a/OpenAI/src/Custom/Chat/Streaming/StreamingChatCompletionUpdate.cs#L42-L102) unterscheidet `FinishReason`, Inhalts- und Werkzeugupdates. Tool-Argumentfragmente erst vollständig je Aufruf zusammensetzen, vor jedem Effekt deterministisch gegen das Schema und die Autorisierung prüfen. `Length` und fehlenden Abschluss nicht als Erfolg markieren. `Stop` beendet eine Ausgabe; er besagt nichts über weiterhin offene Aufgaben oder externe Effekte.

**Quellen-Nachprüfung 10.12.2026:** Die nun verlinkte Methode ist der generierte POST-Pfad `CreateCompleteChatRequest`, nicht die GET-Listenabfrage. Das belegt den Quellpfad, aber keinen echten HTTP-Aufruf. Bei Ollama bleibt das [Kontextprofil vom Ausgabe-Budget getrennt](../lokal/openai-python-lokale-api-vertraege.md#ollama-eine-ausgabegrenze-ersetzt-kein-kontextfenster).

## Praxisprobe: Ein SDK-Aufruf kann mehrere POST-Versuche auslösen

**Ausgeführt am 01.01.2027:** Python 3.12.16 mit OpenAI 3.66.0 und HTTPX2 2.18.4; C# mit OpenAI 2.15.0, System.ClientModel 1.16.0, SDK 10.0.404 und Laufzeit 10.0.15 (Linux x64). Beide echten SDKs rufen jeweils einmal `chat/completions` auf, mit eigens kontrolliertem Transport: Python `MockTransport`, C# `HttpClientPipelineTransport` und selbst implementiertem `HttpMessageHandler`. Kein Socket, kein Modellserver, kein echter Schlüssel. Die künstliche Antwort liefert zuerst den bezeichneten Fehler, danach 200 (außer beim dauerhaften 503). Eine Fixture zählt jeden tatsächlich am Transport angekommenen POST; Modell, Pfad, Nachricht und innerhalb jedes Falls identische Requestbytes sind überprüft.

| Erster Fehler / Konfiguration | Python: Requests / Ergebnis | C#: Requests / Ergebnis |
| --- | --- | --- |
| 503, danach 200, Standard | 2 / 200 | 2 / 200 |
| 409, danach 200, Standard | 2 / 200 | 1 / 409 |
| 429 mit `x-should-retry: false`, danach 200 | 1 / 429 | 2 / 200 |
| 400 mit `x-should-retry: true`, danach 200 | 2 / 200 | 1 / 400 |
| 503, Retry ausdrücklich 0 | 1 / 503 | 1 / 503 |
| Dauerhafter 503, Standard | 3 / 503 | 4 / 503 |

Die Header-Gegenfälle sind besonders wichtig: Das Python-SDK 3.66.0 wertet `x-should-retry` aus, während der hier getestete Standard-C#-Pfad dem Status folgt. Ein Hinweis, der in einem Adapter Wiederholungen verhindert, genügt nicht in jedem anderen Adapter. Für alle Fehler setzte die Fixture `retry-after-ms: 1`; es wurden keine Wartezeiten gemessen und keine Aussage über die Unterstützung oder Prio dieses Zeitheaders durch .NET abgeleitet. In allen geprüften Requests fehlte `Idempotency-Key`. Die Python-Quelle erzeugt intern einen Schlüssel für Nicht-GET-Aufrufe und hält ihn bei Retries fest; der Header wird aber nur ausgegeben, wenn der konkrete Client den Headerpfad konfiguriert. Weder ein interner Schlüssel noch ein empfangener POST bescheinigt die Deduplizierung durch einen Server.

**Architekturfolge:** Wenn der Agent Host selbst das Budget für Provideraufrufe und Wiederholungen verwaltet, schalte SDK-Retries explizit ab (`max_retries=0`, `RetryPolicy = new ClientRetryPolicy(0)`). Zähle für verbleibende Transportschichten die tatsächlichen Versuche, nicht bloß die Anzahl der Agent-Methodenaufrufe. Prüfe Status- und Headerverträge je SDK-Version. Nach unklarer externer Wirkung erst den Zielzustand abgleichen; kein pauschaler Retry des gesamten Agenten. Handbuch [11.2 Modell-Routing](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/02_Modell-Routing.md) fordert bereits begrenzte, zulässige Fallbacks; der Transportbefund präzisiert die Messgrenze, widerspricht dem nicht.

**Originalquellen:** [Python 3.66.0, Retry-Entscheidung und interne ID](https://github.com/openai/openai-python/blob/bad7d98b0ae4702a5ce4c7db48552fca25637095/src/openai/_base_client.py#L932-L977), [bedingte Header-Erstellung](https://github.com/openai/openai-python/blob/bad7d98b0ae4702a5ce4c7db48552fca25637095/src/openai/_base_client.py#L549-L551), [.NET 2.15.0 README](https://github.com/openai/openai-dotnet/blob/df2ac26b0f466aa022d5418833cdf70d86cfd40a/README.md#automatically-retrying-errors), [System.ClientModel 1.16.0, ClientRetryPolicy](https://github.com/Azure/azure-sdk-for-net/blob/dcd5b3aadd7fe3ebc73a22408cb514bd18ec3e6f/sdk/core/System.ClientModel/src/Pipeline/ClientRetryPolicy.cs#L251-L270).

[Reproduzierbare Probe mit Paketständen und Sollausgabe](../../beispiele/openai-sdk-retry/README.md). Dieser Test misst die echte SDK-/Pipelineentscheidung am kontrollierten HTTP-Ersatz, nicht eine reale Netzwerkübertragung, Kosten, Inferenz, Serveridempotenz oder Tool-Ausführung. Streaming, Verbindungsfehler, tatsächliche Verzögerungen, andere SDK-Versionen und produktive Provider bleiben getrennte Abnahmen.

## Praxisprobe: Ein normal beendeter SSE-Iterator ist kein Abschlussnachweis

**Ausgeführt am 01.01.2027:** Die beiden tatsächlichen SDKs aus der Retry-Probe empfangen zehn identische künstliche SSE-Bodies (Python 3.66.0 mit HTTPX2 2.18.4, C# 2.15.0 mit System.ClientModel 1.16.0, .NET 10.0.15). MockTransport bzw. HttpClientPipelineTransport mit eigenem HttpMessageHandler liefert jeweils HTTP 200 und text/event-stream. Die Fixture erzwingt genau einen POST, den erwarteten Modellnamen und normalen Chat-Request mit stream=true. Es wird weder ein Socket geöffnet noch ein Modell aufgerufen.

Drei Dinge sind getrennt: Ein vollständig gerahmtes SSE-Ereignis, der fachliche Ausgabegrund finish_reason und das Marker-Ereignis `[DONE]`. Ein normal beendeter Iterator verrät nicht zwingend, weshalb er beendet wurde. In den folgenden Fällen ist A der einzige Text; stop ist der vom Adapter beobachtete Abschlussgrund, „normal“ bedeutet ausschließlich Ende ohne Exception.

| SSE-Body | Python: Updates / Finish / Ende | C#: Updates / Finish / Ende |
| --- | --- | --- |
| Text, Stop, exakter Marker | 2 / stop / normal | 2 / stop / normal |
| Text, EOF | 1 / fehlt / normal | 1 / fehlt / normal |
| Text, Stop, EOF ohne Marker | 2 / stop / normal | 2 / stop / normal |
| Text, Stop ohne abschließende Leerzeile | 1 / fehlt / normal | 1 / fehlt / normal |
| Nur exakter Marker | 0 / fehlt / normal | 0 / fehlt / normal |
| Text, ungültiges [DONE]junk, danach Stop | 1 / fehlt / normal | 1 / fehlt / JsonReaderException |
| JSON über zwei data-Zeilen, Kommentar, Stop, Marker | 2 / stop / normal | 2 / stop / normal |
| CRLF, Stop, Marker | 2 / stop / normal | 2 / stop / normal |
| Text, Marker ohne Stop | 1 / fehlt / normal | 1 / fehlt / normal |
| Text, Stop, ungültiges [DONE]junk | 2 / stop / normal | 2 / stop / JsonReaderException |

Die [HTML-SSE-Spezifikation](https://html.spec.whatwg.org/multipage/server-sent-events.html#parsing-an-event-stream) verlangt eine Leerzeile zum Auslösen eines Ereignisses; ein am EOF unvollständiges Ereignis wird verworfen. Mehrere data-Zeilen desselben Ereignisses werden mit LF verbunden. In den gepinnten [Python-Quellen](https://github.com/openai/openai-python/blob/bad7d98b0ae4702a5ce4c7db48552fca25637095/src/openai/_streaming.py#L63-L118) beendet startswith("[DONE]") die Ausgabe, auch bei ungültigem Nachsatz. Der [asynchrone C#-Enumerator](https://github.com/openai/openai-dotnet/blob/df2ac26b0f466aa022d5418833cdf70d86cfd40a/OpenAI/src/Utility/AsyncSseUpdateCollection.cs#L141-L243) vergleicht die Markerbytes exakt und leitet sonst das Ereignis zur Deserialisierung weiter. Auch der [synchrone Quellpfad](https://github.com/openai/openai-dotnet/blob/df2ac26b0f466aa022d5418833cdf70d86cfd40a/OpenAI/src/Utility/SseUpdateCollection.cs) verwendet den exakten Vergleich; ausgeführt wurde hier nur der asynchrone C#-Pfad.

**Konsequenz:** Verwerfe unvollständige Streams, auch wenn sie ohne Exception enden. Falls für deinen konkreten Provider das exakte Marker-Ereignis verbindlich ist, muss der Adapter es an einer beobachtbaren Roh-SSE-Grenze separat nachweisen; ein Stop-Update plus normales Iteratorende beweist es im Python-Profil nicht. Die bloße Existenz eines Markers wiederum beweist keinen Stop-Grund. Definiere die erforderlichen Abschlussfelder pro Route und Provider, validiere Tool-Argumente separat, und speichere einen Auftrag erst nach fachlicher Abnahme als erledigt. Das ist keine Aussage darüber, dass alle kompatiblen Provider zwingend denselben Marker-Vertrag besitzen.

[Reproduzierbare Probe mit Paketständen und Sollausgaben](../../beispiele/openai-sdk-sse/README.md). Kein realer HTTP-/TCP-/Framing-Verlust-/Timeout-/Modell-/Tool-/Responses-Test, keine Lastmessung. Der [Handbuchabschnitt 6 Provider und APIs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md) fordert bereits getrennte Fehler-/Streaming-Verträge und HTTP-Fixtures. Die Probe konkretisiert diese Anforderung; sie belegt keinen Handbuchfehler.

## Kleines Beispiel für die Adapterschicht

Quellcodebasiertes C#-Muster, **nicht kompiliert oder ausgeführt**. Es setzt einen bereits lokal installierten Ollama-Server und den exakten Namen eines ausdrücklich zugelassenen lokalen Modells voraus. `local-placeholder` ist für den von Ollama dokumentierten Dummy-Key-Pfad und keine Zugriffskontrolle. Für die streng lokale Variante Remote-Modelle und externe Erreichbarkeit auch serverseitig begrenzen.

```csharp
using System;
using System.ClientModel;
using System.ClientModel.Primitives;
using OpenAI;
using OpenAI.Chat;

static ChatClient CreateLocalChatClient(string approvedLocalModel)
{
    ArgumentException.ThrowIfNullOrWhiteSpace(approvedLocalModel);
    return new ChatClient(
        model: approvedLocalModel,
        credential: new ApiKeyCredential("local-placeholder"),
        options: new OpenAIClientOptions
        {
            Endpoint = new Uri("http://127.0.0.1:11434/v1/"),
            RetryPolicy = new ClientRetryPolicy(0),
            NetworkTimeout = TimeSpan.FromSeconds(30)
        });
}

// Der Aufrufer setzt bei jedem Run zusätzlich eine eigene Gesamtabbruchfrist
// und reicht den CancellationToken an den SDK-Aufruf weiter.
```

[NetworkTimeout](https://learn.microsoft.com/en-us/dotnet/api/system.clientmodel.primitives.clientpipelineoptions.networktimeout) gilt für eine einzelne Netzwerkoperation, nicht als globales Run-Budget. [ClientRetryPolicy](https://learn.microsoft.com/en-us/dotnet/api/system.clientmodel.primitives.clientretrypolicy) ist die Pipeline-Erweiterung. In einer echten Anwendung an einer Stelle konfigurieren und den Client wiederverwenden; für eine Remote-Instanz den Endpunkt nicht stillschweigend austauschen. Normierte Fehler im Application Layer können etwa `Unavailable`, `Cancelled`, `IncompleteStream`, `UnsupportedFeature` und `InvalidToolArguments` unterscheiden. Provider-Rohtext nicht ungeprüft als Nutzerstatus oder Tool-Anweisung behandeln.

## Weitere geplante Abnahme ohne Modellserver

| Lokaler Stub | Erwartete Prüfung |
| --- | --- |
| Erfasst Ziel-URL, Session- und Modellfelder | Genau `POST /v1/chat/completions`; kein externer Host und kein echter Schlüssel. Zwei Requests mit identischem Verlauf liefern nachvollziehbar denselben Stub-Fall. |
| 503 und danach eine mögliche Antwort | Bei Retry 0 genau ein HTTP-Aufruf. Bei ausdrücklich getrennter Retry-Probe Obergrenze und Gesamtfrist kontrollieren. |
| Zwei Deltas, dann EOF ohne Finish | Ausgabe nur als unvollständig markieren; kein Tool ausführen und keinen Task abschließen. Ein Text-Delta mit EOF ist oben als SDK-Gegenprobe belegt; der konkrete Anwendungsabschluss bleibt offen. |
| Tool-Argumente in mehreren Deltas, gültiges Ende | Zusammengehörigkeit per Aufruf prüfen, Schema und Allowlist anwenden; fehlerhafte/abgebrochene Variante führt zu null Tool-Aufrufen. |
| Abbruch vor bzw. nach erstem Delta | Token durchreichen, Ergebnis als abgebrochen werten, keinen Neustart im Hintergrund unterstellen. |

Danach die gleiche Matrix erst mit der **installierten** Ollama- oder LM-Studio-Version und einem ausgewählten Modell wiederholen. Die [Servergrenzen für Responses und gespeicherten Gesprächszustand](../lokal/openai-python-lokale-api-vertraege.md) gelten für beide Sprachen. Ein echter Responses-Adapter ist ein eigener, separat abgenommener Pfad. Die übrigen geplanten Anwendungsfälle wurden nicht ausgeführt. Die kontrollierten SDK-Proben sind kein Netzwerk-/Modelllauf oder Nachweis der Kompatibilität mit einem realen Modellserver.

[Handbuch 11.2: Modell-Routing](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/02_Modell-Routing.md) und [Agents SDK: Session und RunState](../agentic/openai-agents-sdk-zustandsgrenzen.md) vertiefen Betriebsgrenzen bzw. den darüberliegenden Agentenablauf.

Für Ollamas **native API** siehe [NDJSON: Streaming-Abschluss und Abbruch](../lokal/ollama-streaming-abschluss-und-abbruch.md). Der dort dokumentierte Terminalzustand darf nicht auf SSE übertragen werden.
