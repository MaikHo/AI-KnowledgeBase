---
title: "Ollama-Streaming: Teilantwort, Fehler und Abschluss sicher trennen"
kind: guide
updated: 2027-01-01
tags: [ollama, streaming, ndjson, sse, dotnet, python]
description: "Native Ollama-Streams von OpenAI-kompatiblen SSE-Streams unterscheiden und Abbruchfälle in beiden Clients prüfen."
---

# Ollama-Streaming: Teilantwort, Fehler und Abschluss sicher trennen

Im Chat erscheint bereits Text, dann bricht die Verbindung ab. Diese Teilantwort kann der Nutzer lesen, aber die Anwendung darf sie nicht als abgeschlossenes Ergebnis speichern. Gerade bei einem Agenten darf das Ende einer Leseschleife keinen Auftrag als erledigt markieren.

## Den Vertrag des Endpoints prüfen

Natives Ollama `/api/chat` liefert bei Streaming JSON-Objekte zeilenweise (NDJSON). Am Ende steht im erfolgreichen Transportfall ein Objekt mit `done: true`. `done_reason` beschreibt, wie die Generierung endete. Ein Fehler während des Streams kommt als JSON-Objekt mit `error`; der bereits gesendete HTTP-Status bleibt unverändert. Auch ohne Fehlerobjekt ist EOF vor `done: true` unvollständig. [Ollama Streaming](https://docs.ollama.com/api/streaming) · [Ollama Fehlervertrag](https://docs.ollama.com/api/errors#streaming-errors) · [Chat-API](https://docs.ollama.com/api/chat)

OpenAI-kompatible Streams verwenden dagegen Server-Sent Events. Dort ist eine JSON-Zeile allein noch kein Event und der native `done`-Check nicht der richtige Parser. [Python-Adapter](openai-python-lokale-api-vertraege.md) und [.NET-Adapter](../dotnet/openai-dotnet-lokaler-chat-adapter.md) behandeln diese Route separat. Transportabschluss ist in beiden Fällen nicht dasselbe wie richtige Fachantwort, vollständige Toolargumente oder bestätigte Wirkung.

## Gemeinsamer Zustandsvertrag für C# und Python

| Beobachtung | Erwarteter Zustand |
| --- | --- |
| Ein oder mehrere Deltas, noch kein Terminalobjekt | Teiltext anzeigen; keinen Abschluss melden. |
| Fehlerobjekt nach HTTP 200 | `ProviderError`; Teiltext sichtbar lassen und als unvollständig kennzeichnen. |
| EOF ohne Terminalobjekt | `IncompleteStream`, nicht `Completed`. |
| Nutzer bricht lokal ab | `Cancelled`; das wirkliche Ende serverseitiger Arbeit nicht aus dem Clientabbruch ableiten. |
| Terminalobjekt mit Ausgabegrenze | `OutputLimit` (Generierung beendet, Antwort unvollständig); keine normale Abschlussquittung und keine Tool-Freigabe. |
| Terminalobjekt ohne belegbaren Abschlussgrund | `UnknownEnd`, ursprünglichen Grund separat erfassen; keine automatische Tool-Freigabe. |
| Terminalobjekt mit normalem Ende | Antwort darf zur fachlichen Prüfung; ein Agentenauftrag braucht weiterhin seinen eigenen Nachweis. |

## SSE: `[DONE]` ist keine Erfolgsquittung

**Quellenvergleich, Ollama v0.40.22:** Der [OpenAI-kompatible SSE-Adapter](https://github.com/ollama/ollama/blob/e6d2dbc2842c67bbb5d5c3fa84139e7c226fe694/middleware/openai.go#L78-L92) kann nach einem Fehler mitten im Stream zuerst ein Fehlerereignis und danach `data: [DONE]` schreiben. Der [Upstream-Test](https://github.com/ollama/ollama/blob/e6d2dbc2842c67bbb5d5c3fa84139e7c226fe694/middleware/openai_test.go#L314-L339) erwartet ausdrücklich diese Abfolge nach einem bereits gesendeten Chunk. Ein Client darf einen gemeldeten Fehler also nicht durch das spätere Endsignal überschreiben.

Auch ein syntaktisch abgeschlossenes Tool-Delta ist noch kein Ausführungsauftrag. Die [Ollama-Abbildung von `done_reason` auf `finish_reason`](https://github.com/ollama/ollama/blob/e6d2dbc2842c67bbb5d5c3fa84139e7c226fe694/openai/openai.go#L429-L457) macht aus `stop` mit bereits gesendetem Tool-Aufruf `tool_calls`, lässt aber `length` und unbekannte nichtleere Gründe unverändert. `length` kann also zusammen mit vorherigen Tool-Deltas auftreten. Den Abschlussgrund je Antwortvariante prüfen, die Argumente erst nach dem Abschluss zusammensetzen und validieren und erst dann eine separat autorisierte Tool-Aktion zulassen. Einen Fehler, eine Ausgabegrenze oder einen unbekannten Abschlussgrund nicht als Erfolg markieren.

**Prüfumfang:** Gepinnter Adapter und dessen Tests gelesen; fünf kleine synthetische SSE-Ereignisfolgen in Python geprüft. Kein Ollama-, LM-Studio-, Netzwerk- oder Modelllauf. Die Zuordnung gilt für den geprüften Ollama-Adapter, nicht pauschal für kompatible Server.

## Native API: Das SDK kann ohne normalen Abschluss zurückkehren

**Quellenvergleich, Ollama v0.40.25 und Python-SDK 0.6.5 (23.12.2026).** Die [native ChatResponse](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/api/types.go#L681-L685) besitzt ein separates, optional ausgegebenes Feld `done_reason`. Der [Modellserver unterscheidet `length` und `stop`](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/llm/server.go#L275-L293). Bei explizitem `done: true, done_reason: "length"` ist die Ausgabegrenze erreicht, auch wenn bereits Text oder Toolargumente vorliegen. Daraus folgt kein erfolgreich beendeter Agentenauftrag.

Eine wichtige Feinheit: Derselbe native Abschlussgrund wird je nach API-Variante unterschiedlich dargestellt. Der [nicht gestreamte OpenAI-Adapter](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/openai/openai.go#L350-L359) liefert bei leerem Grund einen Nullwert; die [SSE-Funktion FinishChunk](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/openai/openai.go#L432-L441) setzt einen leeren Grund dagegen auf `stop` und kann ihn bei zuvor gesendetem Tool-Aufruf zu `tool_calls` umschreiben. Der [Upstream-Test für leeren Grund und Ausgabegrenzen](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/openai/openai_test.go#L1186-L1251) wurde gelesen, nicht ausgeführt. Der [Middleware-Aufruf](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/middleware/openai.go#L149-L162) erfolgt bei `Done`. Die Tabelle ist eine **Quellcode-Ableitung**, keine gemessene reale Modellantwort:

| Nativer Grund im Terminalobjekt | OpenAI-JSON-Antwort | OpenAI-SSE, ohne / mit zuvor gesendetem Tool |
| --- | --- | --- |
| `stop` | `stop` bzw. `tool_calls` | `stop` / `tool_calls` |
| `length` | `length` | `length` / `length` |
| leer | `null` | `stop` / `tool_calls` |
| unbekannter nichtleerer Wert | ursprünglicher Wert | ursprünglicher Wert |

Ein kompatibler Client kann den ursprünglichen fehlenden Grund nicht aus einem bereits normalisierten SSE-Endsignal rekonstruieren. Ein `finish_reason: "stop"` alleine beweist nicht, dass die darunterliegende native Antwort diesen Grund ausdrücklich enthielt.

**Tatsächlich ausgeführte Python-Probe:** Der [SDK-Quellcode v0.6.5](https://github.com/ollama/ollama-python/blob/e49895cccdcb4d97550563519482d78baadf2cbc/ollama/_client.py#L178-L204) liefert typisierte Frames, prüft aber nach dem Ende seiner Leseschleife nicht nochmals `done`. [Das Response-Modell](https://github.com/ollama/ollama-python/blob/e49895cccdcb4d97550563519482d78baadf2cbc/ollama/_types.py#L230-L241) erlaubt einen fehlenden Grund. Mit CPython 3.12.16, ollama 0.6.5, httpx 0.29.0 und pydantic 2.14.4 wurde derselbe [vollständige Prüfsatz](../../beispiele/ollama-stream-abschluss/native_terminal_probe.py) zweimal ausgeführt: jeweils sechs Tests erfolgreich. Der HTTP-Transport war ausschließlich ein Mock, keine Verbindung zu einem laufenden Ollama-Server.

- `stop` und `length` lieferten dieselben zwei Textteile und je ein terminales Objekt; die Anwendung unterschied sie anhand des Grunds.
- Ein fehlender Grund blieb `None`, ein unbekannter Grund blieb unverändert.
- EOF ohne `done: true` beendete die SDK-Iteration ohne Ausnahme; der eigene Prüfer erkannte die unvollständige Antwort.
- Ein Fehlerobjekt nach einem Delta löste bei HTTP 200 eine SDK-`ResponseError` aus.
- Auch ohne Streaming blieben Ausgabegrenze und fehlender Grund unterscheidbar.

Nachbauen in einer frischen Python-Umgebung (Installation benötigt Zugriff auf das Paketregister, der Test selbst keinen Modellserver):

```bash
python -m venv .venv
.venv/bin/python -m pip install ollama==0.6.5 httpx==0.29.0 pydantic==2.14.4
.venv/bin/python native_terminal_probe.py
```

Der Aufruf setzt voraus, dass die Datei aus dem verlinkten Beispielverzeichnis vorliegt. Unter Windows lautet der Python-Pfad entsprechend `.venv\Scripts\python.exe`. Die Probe verwendet ausschließlich `MockTransport` und `trust_env=False`; die beim SDK-Import erzeugte Standardinstanz wird nicht für Anfragen verwendet. In der Testumgebung war wegen eines voreingestellten SOCKS-Proxys ohne optionales SOCKS-Paket für den rein lokalen Mock-Prozess eine proxyfreie Prozessumgebung nötig.

**C#-Gegenprobe (Prüfplan, nicht ausgeführt):** Einen `HttpMessageHandler` mit denselben NDJSON-Datensätzen und denselben nicht gestreamten JSON-Antworten verwenden. Der Adapter soll Textdeltas unabhängig vom terminalen Zustand behandeln, `length` als Ausgabegrenze und EOF vor `done` als unvollständig melden. Ein fehlender oder unbekannter Grund ist ohne separaten Versionsvertrag kein normaler Abschluss. Ein eigener Abnahmetest muss zusätzlich beweisen, dass bei allen diesen negativen Fällen kein Tool aufgerufen und kein Gespräch als vollständig abgeschlossen gespeichert wird. Die Python-Probe prüft nur den Modellantwort-Vertrag, nicht die tatsächliche fachliche Wirkung.

Der [Provider-Vertrag im technischen Handbuch, Kapitel 2.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md) fordert bereits eine explizite Behandlung unbekannter Abschlussgründe. Der konkrete Ollama-Versuch vertieft diese Empfehlung, ohne einen Fehler im Handbuch nachzuweisen. Kein tatsächlicher Modell-, .NET-, Go- oder Lasttest.

### Praxisprobe: Ein SDK-Boolean ist kein Rohfeldnachweis

**Quellenvergleich, 01.01.2027.** Die native [ChatResponse in Ollama v0.40.26](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/api/types.go#L665-L685) definiert `done` als bool und `done_reason` als optional ausgegebenen String. Das [Python-Response-Modell 0.6.5](https://github.com/ollama/ollama-python/blob/e49895cccdcb4d97550563519482d78baadf2cbc/ollama/_types.py#L230-L241) verwendet dagegen `Optional[bool]` und `Optional[str]`. Der [synchron aufgerufene SDK-Pfad](https://github.com/ollama/ollama-python/blob/e49895cccdcb4d97550563519482d78baadf2cbc/ollama/_client.py#L178-L204) deserialisiert die Zeile zunächst mit `json.loads`, prüft beim Streaming die Truthiness eines Fehlerfelds und bindet anschließend in das Response-Modell. Beim nicht gestreamten Pfad erfolgt hingegen nach der [HTTP-Statusprüfung](https://github.com/ollama/ollama-python/blob/e49895cccdcb4d97550563519482d78baadf2cbc/ollama/_client.py#L141-L149) direkt die Modellbindung. [Pydantic 2.14.4: Booleans](https://github.com/pydantic/pydantic/blob/1642a816171707dd8c58da6fff8061a59348402c/docs/api/standard_library_types.md#booleans) beschreibt zulässige Typumwandlungen und den strengen Modus. Ein typisiertes boolean nach dieser Konvertierung beweist daher nicht den ursprünglichen JSON-Typ oder eindeutige Schlüssel.

In .NET prüft das bestehende Labor den JSON-Typ mit `JsonValueKind.True` bzw. `False`, aber beim DOM ist die Annahme mehrerer gleichnamiger Eigenschaften standardmäßig erlaubt. [.NET 10.0.15: JsonDocumentOptions.AllowDuplicateProperties](https://github.com/dotnet/runtime/blob/a3788b71495457354b64ca8040b6ded5ff6ca4f9/src/libraries/System.Text.Json/src/System/Text/Json/Document/JsonDocumentOptions.cs#L73-L87) beschreibt die strengere Option. [`TryGetProperty`](https://github.com/dotnet/runtime/blob/a3788b71495457354b64ca8040b6ded5ff6ca4f9/src/libraries/System.Text.Json/src/System/Text/Json/Document/JsonElement.cs#L231-L264) sucht den letzten gleichnamigen Eintrag und ist allein keine Dublettenprüfung.

**Eigene ausgeführte Gegenprobe:** Dieselben 20 künstlichen Einzelobjekte wurden mit der tatsächlich installierten Python-SDK-Version 0.6.5 (Python 3.12.16, HTTPX 0.29.0, Pydantic 2.14.4) jeweils über Streaming- und Batch-`chat` getestet, HTTP 200 über `MockTransport` ohne Netzwerk. Parallel wurde jedes unveränderte Rohobjekt mit Python und mit .NET 10.0.15 / SDK 10.0.404 `JsonDocument` geprüft. Der .NET-Pfad hat keinen Anbieter-SDK und keine HTTP-Schicht. Die Zellen geben die tatsächliche Entscheidung des vereinfachten Anwendungsprüfers wieder; `Candidate` bedeutet nur Übergabe an eine weitere Prüfung, nie fachlichen Erfolg oder Tool-Freigabe.

| Synthetisches Rohfeld (übrige Felder passend) | Python SDK Stream / Batch | .NET DOM Standard | Strenger Rohpfad Python/.NET |
| --- | --- | --- | --- |
| `done:true, done_reason:"stop"` | Candidate / Candidate | Candidate | Candidate |
| `done:false` | Incomplete / Incomplete | Incomplete | Incomplete |
| `done` fehlt oder null | Incomplete / Incomplete | ProtocolError | ProtocolError |
| `done:"true"`, `1` oder `"yes"` | Candidate / Candidate | ProtocolError | ProtocolError |
| `done:2` | ValidationError / ValidationError | ProtocolError | ProtocolError |
| Doppelt `done:false, done:true` (auch escaped Name) | Candidate / Candidate | Candidate | ProtocolError |
| Doppelt `done:true, done:false` | Incomplete / Incomplete | Incomplete | ProtocolError |
| Doppelt Grund `"length", "stop"` | Candidate / Candidate | Candidate | ProtocolError |
| Grund `"length"` | OutputLimit / OutputLimit | OutputLimit | OutputLimit |
| Unbekannter oder fehlender Grund | UnknownEnd / UnknownEnd | UnknownEnd | UnknownEnd |
| Grund null | UnknownEnd / UnknownEnd | ProtocolError | ProtocolError |
| Grund Zahl oder Array | ValidationError / ValidationError | ProtocolError | ProtocolError |
| Terminal plus `error:"synthetic"` | ProviderError / Candidate | ProviderError | ProviderError |
| Terminal plus `error:""` | Candidate / Candidate | ProviderError | ProviderError |

**Anwendung:** Eindeutigkeit der Namen und exakten JSON-Typ von `done` vor einer verlustbehafteten DTO-Bindung prüfen. In Python zeigt die Probe `object_pairs_hook` und `type(frame.get("done")) is bool`, in .NET `JsonDocumentOptions { AllowDuplicateProperties = false }` plus `ValueKind`-Prüfung. Das Rohprofil behandelt ein vorhandenes Fehlerfeld vorsorglich als Fehler, auch wenn es leer ist; das ist eine bewusst strengere Host-Regel. Eine unvollständige Einzel-Fixture ist noch kein Beweis für einen abgebrochenen Gesamtstream. Der konkrete Providervertrag, vollständige Framing-/Schema-Prüfung, Byte-/Zeitbudget und bestätigtes Ende bleiben weitere Schritte. Insbesondere können nach der SDK-Normalisierung doppelte Namen nicht nachträglich wiederhergestellt werden. Das Handbuch fordert bereits [Kapitel 2.6: Provider- und Fehlervertrag](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md), sicherheitsrelevante Informationen nicht still zu verwerfen; dieser Nachweis konkretisiert das ohne einen dortigen Fehler zu belegen.

[Vollständige Probe, Sollausgaben und Startbefehle](../../beispiele/ollama-terminal-wire/README.md). In diesem Test gibt es keinen Modellserver, keine echten Tool-Aufrufe, keine reale Inferenz, keine Produktionslast, keine Prüfung der asynchronen Python-SDK-Klasse oder des tatsächlichen Speicherns/Abbrechens eines Agentenauftrags. Die bewusst widersprüchlichen HTTP-200-Objekte belegen die Decodergrenze, nicht dass ein echter Ollama-Server solche Antworten erzeugt.

## Neu verbinden oder neu ausführen?

Ein sichtbarer Textanfang ist kein Nachweis, dass der Auftrag beendet ist. Eine rein lesende Anfrage kann die Anwendung nach einem Transportfehler bewusst als neuen Versuch starten, solange das Laufbudget es zulässt. Bereits angezeigten Text nicht unbesehen mit dem neuen Versuch verketten. Sobald ein Werkzeug eine Änderung ausgelöst haben könnte, vor einem Retry zuerst den tatsächlichen Effekt unter der stabilen Auftrags-ID prüfen. Aus einem Verbindungsfehler folgt nicht, dass die Änderung ausgeblieben ist. Für die spätere Anzeige im Browser gilt zusätzlich: [SignalR-Reconnect ersetzt keine persistente Inbox](../dotnet/signalr-reconnect-ist-keine-inbox.md).

## Quellengestützter Prüfplan

**C#:** Antwort per `HttpCompletionOption.ResponseHeadersRead` öffnen und nativen Body zeilenweise lesen. Das CancellationToken für das tatsächliche Lesen und eine separate Gesamtlaufzeit verwenden; bei diesem Abschlussmodus gilt `HttpClient.Timeout` nur bis zur Rückkehr nach den Headern. Auch `HttpClient.MaxResponseContentBufferSize` begrenzt den anschließend gestreamten Body nicht automatisch. Begrenze deshalb die insgesamt gelesenen Bytes und die Größe eines einzelnen NDJSON-Datensatzes beim Lesen, bevor du den ganzen Datensatz als String anlegst oder deserialisierst. Bei Überschreitung den Stream schließen und den Teiltext als unvollständig markieren. [Microsoft: HttpCompletionOption (.NET 10)](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpcompletionoption?view=net-10.0)

**Python:** Den HTTP-Client als Stream öffnen und den Response bei Fehler oder Abbruch zuverlässig schließen. Ein Read-Timeout begrenzt das Warten auf Daten, nicht die Gesamtdauer eines Agentenlaufs. Für einen strikten NDJSON-Parser Bytes bis LF (oder CRLF) sammeln und die Größe begrenzen, **bevor** daraus eine vollständige Zeile wird. HTTPX 0.28.1 puffert in `iter_lines()` die gesamte Zeile und trennt auch an Unicode-Zeilentrennern. Damit kann selbst ein gültiger JSON-String mit U+2028 fälschlich in zwei Teile zerfallen. Für unkomprimierte Antworten ist `iter_bytes()` mit eigenem Datensatz- und Gesamtlimit ein passender Ausgangspunkt; bei komprimierten Antworten muss zusätzlich die Dekompression begrenzt sein. [NDJSON-Spezifikation](https://github.com/ndjson/ndjson-spec/blob/8a5a2350ff95fd356993b827f63c5733a9d4f1a6/README.md#3-functional-specification) · [HTTPX 0.28.1: Zeilen-Decoder](https://github.com/encode/httpx/blob/26d48e0634e6ee9cdc0533996db289ce4b430177/httpx/_decoders.py#L321-L377) · [HTTPX: Timeouts](https://www.python-httpx.org/advanced/timeouts/)

Für beide Clients dieselben synthetischen NDJSON-Fixtures einsetzen: normaler Abschluss, fehlendes Ende, Fehlerobjekt nach Teiltext und Abbruch. Zusätzlich ein UTF-8-Zeichen und eine JSON-Zeile über zwei Netzwerkblöcke splitten, damit der Test verhindert, dass TCP-/HTTP-Blöcke als vollständige Nachrichten geparst werden. Zusätzlich eine Antwort mit sofort eintreffenden Headern und verzögertem Body sowie einen synthetischen NDJSON-Datensatz oberhalb des Byte-Limits vorsehen. Der Body muss an der eigenen Frist beziehungsweise am eigenen Limit scheitern, nicht als abgeschlossen gelten. First Text, Transportende und fachlichen Abschluss separat beobachten. **Stand 15.12.2026:** Primärdokumentation abgeglichen; kein eigener Modell-, Netzwerk- oder Laufzeittest zu diesem Stand.

**Python-Teilprüfung, 19.12.2026:** Synthetischer HTTPX-ByteStream ohne Server oder Modell. Ein über Blöcke geteiltes UTF-8-Zeichen blieb mit LF-Framing erhalten. Bei einem gültigen JSON-String mit absichtlichem U+2028 lieferte `iter_lines()` statt eines Datensatzes zwei Fragmente. Bei einer Testzeile oberhalb des Limits wurde der nachgelagerte Zeilencheck erst nach dem Trennzeichen erreicht; die Prüfung auf Byteblöcken stoppte schon beim Überschreiten. Geprüft wurde nur das Python-Framing, nicht Provider-Abbruch, TLS oder Kompression.

### Timeout: Aufhören zu warten ist nicht dasselbe wie Abbrechen

`Task.WaitAsync` in .NET 10 begrenzt das Warten des Aufrufers. Bei einem Timeout beendet die [Implementierung](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/Task.cs#L2826-L2908) den wartenden Task, nicht die ursprüngliche Arbeit. Wer auch das Lesen abbrechen will, muss das CancellationToken in den tatsächlichen Lesevorgang geben und dessen Ende separat beobachten. Das ist eine Quellenprüfung, kein eigener .NET-Lauf.

In Python 3.12 verhält sich [`asyncio.wait_for`](https://github.com/python/cpython/blob/2c2462afc5d978d31f3d073001fc202d269917ff/Lib/asyncio/tasks.py#L472-L513) anders: Die Frist löst einen Abbruchversuch am erwarteten Task aus. Der Aufrufer kann länger warten, während der Task aufräumt. Fängt der Task `CancelledError` ab und liefert stattdessen einen Wert, kann der Aufruf trotz abgelaufener Frist diesen Wert zurückgeben. [`asyncio.wait`](https://github.com/python/cpython/blob/2c2462afc5d978d31f3d073001fc202d269917ff/Lib/asyncio/tasks.py#L435-L469) meldet bei Timeout dagegen noch laufende Tasks als `pending`, ohne sie abzubrechen.

**Synthetische Probe, Python 3.12.16:** Drei Fälle mit `asyncio.Event` statt Sleeps: Während der blockierten Aufräumarbeit war `wait_for` noch nicht beendet. Nach Freigabe kam entweder `TimeoutError` oder, bei bewusst abgefangenem Abbruch, der verspätete Wert. In der Kontrollprobe mit `wait` lief der Task weiter und sein Besitzer konnte den späteren Abschluss abholen. Kein HTTP- oder Modellaufruf. Für beide Clients gilt: Client-Timeout, Ende des lokalen Tasks und bestätigtes Ende der Serverarbeit getrennt erfassen. Einen Modellslot nicht allein wegen einer lokal abgelaufenen Wartefrist als frei melden.

### Eine abgelaufene Deadline vor der Abschlussentscheidung erneut prüfen

Ein Stream-Adapter kann das letzte Textstück bereits geliefert haben, bevor er den Abschlussgrund verarbeitet. Zwischen diesen beiden Schritten kann der Nutzer den Auftrag abbrechen oder die Frist verstreichen. Ein bereits gepufferter Terminaldatensatz braucht beim nächsten Abruf möglicherweise keinen neuen asynchronen Lesevorgang. Die Klassifikation des Abschlusses ist daher eine eigene Grenze: Ein wirksamer Timeout am HTTP-Read garantiert nicht, dass die Anwendung diese Grenze rechtzeitig erreicht.

**Quellenvergleich:** In CPython 3.12.16 plant [asyncio.Timeout.reschedule](https://github.com/python/cpython/blob/v3.12.16/Lib/asyncio/timeouts.py#L50-L75) einen bereits vergangenen Zeitpunkt mit `call_soon` ein. Erst der [Timeout-Callback](https://github.com/python/cpython/blob/v3.12.16/Lib/asyncio/timeouts.py#L121-L126) fordert die Cancellation an; `expired()` beschreibt den Zustand des Context Managers, nicht einfach den Vergleich mit der Uhr. Beim [Kontextende](https://github.com/python/cpython/blob/v3.12.16/Lib/asyncio/timeouts.py#L97-L119) wird ein noch ausstehender Callback wieder abbestellt. In .NET 10 prüft [CancellationToken.ThrowIfCancellationRequested](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Private.CoreLib/src/System/Threading/CancellationToken.cs#L347-L369) das tatsächliche Cancellation-Signal; ein Zeitbudget lässt sich zusätzlich mit dem monotonen [TimeProvider.GetElapsedTime](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/Common/src/System/TimeProvider.cs#L83-L125) prüfen.

**Ausgeführte Python-Probe (23.12.2026):** [Vollständiger Prüfsatz](../../beispiele/ollama-stream-abschluss/terminal_deadline_probe.py), CPython 3.12.16, Standardbibliothek, fünf Tests dreimal bestanden. Die künstliche asynchrone Quelle liefert zuerst Text und dann einen bereits verfügbaren Abschlussgrund. Nach dem Text setzt der Test die Deadline bewusst in die Vergangenheit. Kein Sleep mit frei gewählter Zeitspanne, kein Modellserver und kein HTTP. Die folgenden Ergebnisse zeigen den Unterschied zwischen Zeitprüfung und einer Cancellation, die erst im Event Loop verarbeitet wird.

| Beim erneuten Abruf des Abschlusses | Beobachtetes Ergebnis |
| --- | --- |
| Keine neue Suspension und keine eigene Zeitprüfung | `OutputLimit` trotz abgelaufener Frist; `timeout.expired()` ist noch falsch. |
| Expliziter Vergleich mit monotoner Deadline | `Deadline` statt `OutputLimit`. |
| Kooperative Suspension mit `await asyncio.sleep(0)` | Der geplante Callback führt zum `TimeoutError`. |
| Bereits gesetztes eigenes Abbruchsignal und abgelaufene Frist | Beispielrichtlinie entscheidet `Cancelled`. |
| Rechtzeitige Verarbeitung | `length`, `stop` und unbekannter Grund bleiben getrennt. |

Für einen Host mit getrenntem Nutzerabbruch und Gesamtzeitbudget kann eine C#-Abschlussentscheidung beispielsweise so aussehen. **Ausgeführte C#-Probe (23. und 24.12.2026):** Mit [.NET 10.0.404 und vollständigem Prüfsatz](../../beispiele/terminal-deadline-probe/Program.cs) lässt sich derselbe Vertrag ohne HTTP und ohne Modell nachstellen. Die Uhr wird im Test gezielt auf die Frist gesetzt, während der Timer-Token absichtlich noch nicht signalisiert ist. Der folgende Ausschnitt zeigt die geprüfte Entscheidungsregel:

```csharp
// started kommt von derselben monotonen Uhr wie die Zeitprüfung.
userCancellation.ThrowIfCancellationRequested();
if (deadlineCancellation.IsCancellationRequested ||
    clock.GetElapsedTime(started) >= totalBudget)
{
    return TerminalStatus.Deadline;
}
return ClassifyProviderReason(doneReason);
```

Die [Probe](../../beispiele/terminal-deadline-probe/Probe.csproj) wird mit `dotnet run --project beispiele/terminal-deadline-probe/Probe.csproj -c Release` aus dem Repository-Stamm gestartet. Erwartet werden acht bestandene Einzelprüfungen: rechtzeitiger `length`, `stop` und unbekannter Grund; bei verstrichener Frist ohne eigene Prüfung fälschlich `OutputLimit` bzw. `Complete`; mit zusätzlicher Zeitprüfung jeweils `Deadline`; bei gleichzeitig gesetztem Nutzer-Token `Cancelled`. Das Experiment simuliert einen noch ausstehenden Timer-Callback und misst nicht dessen tatsächliche Verzögerung.

Der externe Abbruch hat hier bewusst Vorrang, wenn beide Bedingungen bereits beobachtet wurden. Das ist eine gewählte Host-Richtlinie, nicht eine Garantie des Providers über die zeitliche Reihenfolge konkurrierender Ereignisse. Eine Cancellation kann unmittelbar nach der Prüfung eintreffen; dieser Code beweist weder einen atomaren Abschluss noch ein Ende der Modellserverarbeit. Bei einer toolgebundenen Änderung muss die fachliche Freigabe und der Nachweis weiterhin an der tatsächlichen Wirkungsgrenze liegen.

Die bestehende [Handbuchstelle Provider und APIs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md) fordert bereits typisierte Fehler und durchgereichten Abbruch. Die Probe konkretisiert diesen Vertrag, ohne einen Fehler im Handbuch nachzuweisen. Für [Agentenparallelität und Budgets](../agentic/kontext-und-run-budgets.md) ist eine lokale Deadline-Meldung damit weiterhin kein Beleg dafür, dass ein Inferenzslot wieder frei ist.

### Go SDK in v0.40.22: Teiltext vor dem Abbruch bleibt Teiltext

Die [Ollama-Release-Notes zu v0.40.22](https://github.com/ollama/ollama/releases/tag/v0.40.22) nennen die Erkennung unterbrochener Streams im Go SDK und in der Desktop-App. Der [versionierte Go-Quellcode](https://github.com/ollama/ollama/blob/v0.40.22/api/client.go#L292-L347) zeigt die Prüfung für native Chat-/Generate-Streams: Ein Callback kann bereits Text erhalten haben; fehlt bei regulärem Streaming der Abschluss, gibt der Gesamtaufruf einen Fehler zurück. Die Prüfung gilt nicht als allgemeines Protokoll für Debug-Rendering, nicht gestreamte Antworten oder OpenAI-kompatibles SSE. In C# und Python muss ein eigener NDJSON-Adapter den Abschluss weiterhin selbst prüfen. Quellenprüfung 13.12.2026, kein eigener Modelllauf.

### Ollama: Eine Entladeantwort bestätigt noch keinen freien Modellslot

**Quellenprüfung 21.12.2026, Ollama v0.40.25.** Die [Ollama-FAQ](https://docs.ollama.com/faq) beschreibt `keep_alive: 0` als sofortiges Entladen nach der Antwort. Bei einer ausdrücklichen Entladeanfrage (leerer Prompt bei `/api/generate` oder keine Nachrichten bei `/api/chat`) liefert der native Endpoint `done: true` und `done_reason: "unload"`, nachdem er den Scheduler aufgerufen hat. Der [Generate-Handler](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/server/routes.go#L480-L491) wartet dabei nicht auf einen Nachweis, dass der Modellprozess beendet ist; der [Chat-Handler](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/server/routes.go#L3176-L3188) folgt demselben Muster.

Der [Scheduler](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/server/sched.go#L1805-L1834) setzt die Leerlaufdauer für den geladenen Modellprozess auf null. Sind noch Anfragen an denselben Prozess gebunden, wird er nicht allein wegen der Entladeanfrage beendet. Erst [wenn die letzte gebundene Anfrage endet und der Prozess abläuft](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/server/sched.go#L437-L488), kann Ollama ihn entladen. Das [Upstream-Testbeispiel](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/server/sched_test.go#L768-L800) prüft den Abschluss separat über das interne Entladeereignis, mit einem simulierten Modellprozess. Dieser Test wurde hier gelesen, nicht ausgeführt.

Für einen C#- oder Python-Client folgt daraus derselbe Betriebsvertrag: Die Entladeantwort als Bestätigung des Auftrags behandeln, nicht als Messung des GPU-Speichers oder Zusage für die nächste Anfrage. [`GET /api/ps`](https://docs.ollama.com/api/ps) zeigt eine Momentaufnahme der geladenen Modelle; die Annahme der nächsten Anfrage und die tatsächlich verfügbare VRAM-Kapazität bleiben eigene Prüfpunkte. `keep_alive` ist weder ein Request-Timeout noch eine feste Zusage für Modellwechsel. Kein eigener Modell-, Last- oder VRAM-Test.
