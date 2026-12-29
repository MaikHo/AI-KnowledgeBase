---
title: "MCP 2026-07-28: Protokollzustand und Anwendungszustand trennen"
kind: guide
updated: 2026-12-29
tags: [mcp, tool-use, architecture, authorization]
---

# MCP 2026-07-28: Protokollzustand und Anwendungszustand trennen

## Fakten

Das MCP-Projekt beschreibt in der Ausgabe 2026-07-28 einen zustandslosen Protokollkern, Routing über HTTP-Header und cachebare Listenresultate. Das sind Protokollmerkmale, keine Garantie dafür, dass ein bestimmtes SDK, ein Client oder ein Server bereits diese Version unterstützt.

## Einordnung

Ein zustandsloser Transport macht fachliche Freigaben, Berechtigungen und Run-State nicht überflüssig. Identität und Zugriff am Dienst prüfen; nicht aus Toolnamen, Beschreibungen oder Routing-Headern eine Berechtigung ableiten. Leseoperationen und Aktionen mit Seiteneffekten getrennt halten. Für ein bestehendes Tool zuerst prüfen, welche Versionskombinationen tatsächlich unterstützt werden, statt beide Seiten gleichzeitig zu wechseln.

## Praxischeck

Mit einer isolierten Testinstanz eine Matrix aus Client, SDK, Server und ausgehandelter Protokollversion führen. Drei Fälle genügen für den Anfang: Werkzeugliste abrufen, lesenden Aufruf ausführen und einen nicht berechtigten Schreibaufruf verlässlich ablehnen. Bei Antworten mit Fremdtext die Nutzdaten als untrusted input behandeln, nicht als Autorisierung. Keine Ergebnisse als nachgewiesen markieren, solange die Kombination nicht geprüft wurde.

## Zwei Bedeutungen von „stateless“

Die [Versionierungsregeln für 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning) lassen den Client die Revision pro Anfrage deklarieren; der bisherige Initialisierungshandshake und die frühere Session-ID entfallen. Die [versionierte C#-SDK-Doku zum Transportmodus](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/docs/concepts/stateless/stateless.md) trennt diese Revision ausdrücklich von der Betriebsoption für ältere Streamable-HTTP-Clients. Dort kann der Server auf Sessions verzichten, obwohl der Initialisierungs-Lifecycle der älteren Revision weiter gilt. SDK-Namensraum oder Modusname allein belegen keine Protokollkompatibilität. Bei älteren Implementierungen den für sie dokumentierten Lifecycle prüfen, bei 2026-07-28 einen unterstützten und einen explizit nicht unterstützten Versionswert testen.

[Handbuch, Kap. 6.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md) · [Quellenreview](../agentic/handbuch-quellenreview.md#stichprobe-1-mcp-quellen-passen-nicht-auf-dieselbe-protokollgeneration)

## Welche Vertiefung passt zur Frage?

| Frage | Weiterführender Artikel |
| --- | --- |
| Welche Revision wurde ausgehandelt, und brauche ich eine Session? | [Protokollverhandlung über STDIO und HTTP](protokollverhandlung-und-transporte.md) |
| Stimmt die Antwort mit dem angekündigten Tool-Schema überein? | [Tool-Schemas und Serialisierung](tool-schemas-und-serialisierung.md) |
| Wie schütze ich einen neu erzeugten .NET-MCP-Server? | [.NET-Servervorlage und Autorisierung](dotnet-mcp-servervorlage-und-autorisierung.md) |
| Handelt ein Hintergrundagent selbst oder für einen Nutzer? | [Workload Authorization Grant und Nutzerdelegation](workload-authorization-grant.md) |
| Was lässt sich aus einem echten Server und einem Client lernen? | [Hugging Face MCP Server](hugging-face-mcp-server.md) · [OpenCode-MCP-Pooling](opencode-mcp-pooling.md) |

## Quellen

- [MCP: Release-Ankündigung 2026-07-28](https://blog.modelcontextprotocol.io/posts/2026-07-28/)
- [MCP: Spezifikation 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28)

## Bisherige Abschnittslinks

Bestehende Sprungmarken bleiben erhalten und führen zu den ausgelagerten Artikeln.

### SDK-Regression: `required` und `null` sind unterschiedliche Aussagen

→ [Nullable Pflichtfelder und Serializer-Versionen](tool-schemas-und-serialisierung.md#sdk-regression-required-und-null-sind-unterschiedliche-aussagen)

### Praxisprobe: Ein veröffentlichtes Tool-Schema setzt sich nicht selbst durch

→ [Schemaankündigung und tatsächliche Laufzeitvalidierung](tool-schemas-und-serialisierung.md#praxisprobe-ein-veröffentlichtes-tool-schema-setzt-sich-nicht-selbst-durch)

### Praxisprobe: Dasselbe Tool in zwei Protokollgenerationen

→ [STDIO: alte und neue Protokollgeneration gegeneinander prüfen](protokollverhandlung-und-transporte.md#praxisprobe-dasselbe-tool-in-zwei-protokollgenerationen)

### HTTP-Praxisprobe: Automatische Verbindung kann die Revision wechseln

→ [HTTP: Revision und Session-Modus separat beobachten](protokollverhandlung-und-transporte.md#http-praxisprobe-automatische-verbindung-kann-die-revision-wechseln)

### .NET 11: Eine Servervorlage ist keine Zugriffskontrolle

→ [Servervorlage, Endpunkt-Policy und fachliche Rechte](dotnet-mcp-servervorlage-und-autorisierung.md#net-11-eine-servervorlage-ist-keine-zugriffskontrolle)

### Hugging Face MCP: Tool-Liste, Freigabe und Ergebnis sind getrennt

→ [Tool-Katalog, Autorisierung und fachliches Ergebnis](hugging-face-mcp-server.md#hugging-face-mcp-tool-liste-freigabe-und-ergebnis-sind-getrennt)

### OpenCode: MCP-Pooling ist keine Workspace-Freigabe

→ [Verbindungswiederverwendung und Workspace-Grenzen](opencode-mcp-pooling.md#opencode-mcp-pooling-ist-keine-workspace-freigabe)

### Tasks-Erweiterung: `completed` heißt nicht, dass die Fachaktion erfolgreich war

**Quellenprüfung am 13.12.2026.** Der [Entwurf der Tasks-Erweiterung für MCP 2026-07-28](https://tasks.extensions.modelcontextprotocol.io/specification/2026-07-28/tasks) beschreibt asynchrone Tool-Aufrufe, für die beide Seiten die Erweiterung unterstützen müssen. Beim Abruf mit `tasks/get` kann `status: "completed"` auch ein Tool-Ergebnis mit `isError: true` enthalten. `failed` steht dagegen in diesem Entwurf für einen JSON-RPC-Fehler bei der Ausführung. Ein Host wertet deshalb Task-Status **und** Ergebnis aus. Eine abgelaufene Task-ID begründet keinen erneuten Schreibaufruf: Der Host muss zuerst klären, was im Ziel tatsächlich passiert ist. Das ist eine Empfehlung für die Anwendung, kein Versprechen der Erweiterung.

**Wiederanlauf nach Verbindungsverlust, geprüft am 15.12.2026.** Laut [Tasks-Erweiterung](https://tasks.extensions.modelcontextprotocol.io/specification/2026-07-28/tasks#task-creation) darf ein Server den Task-Handle erst zurückgeben, wenn er über `tasks/get` abrufbar ist. Mit einer bereits gespeicherten `taskId` fragt der Client denselben Task nach einem Neustart weiter ab. Wenn schon die erste Antwort verloren ging, fehlt ihm diese ID. Eigene Designregel: Vor dem Senden einen fachlichen Auftragsschlüssel speichern und die unklare Annahme abgleichen, statt den Tool-Aufruf blind zu wiederholen. Die Erweiterung garantiert keine Deduplizierung neuer Aufrufe. Auch die [leere Cancel-Antwort](https://tasks.extensions.modelcontextprotocol.io/specification/2026-07-28/tasks#task-cancellation) bestätigt nur die Anfrage, nicht das tatsächliche Arbeitsende.

**Nicht mit 2025-11-25 verwechseln.** Die [ältere experimentelle Tasks-Spezifikation](https://modelcontextprotocol.io/specification/2025-11-25/basic/utilities/tasks) trennt den Statusabruf (`tasks/get`) vom Ergebnis (`tasks/result`). Dort soll ein Tool-Ergebnis mit `isError: true` zum Task-Status `failed` führen, auch wenn `tasks/result` eine reguläre JSON-RPC-Antwort mit diesem fachlichen Fehler liefert. Der Entwurf für 2026-07-28 liefert das Ergebnis im terminalen Task direkt über `tasks/get`. Adapter sollten deshalb nach Protokollstand unterscheiden, statt denselben Statusablauf für beide Generationen anzunehmen.

**Synthetische Abnahmeidee, nicht ausgeführt:** Ein Testtool beendet seine Task mit einem fachlichen Fehler. Der Host zeigt „Tool meldet Fehler“ statt „Erledigt“ und verändert den fachlichen Zielstatus nicht. Keine Aussage über die Unterstützung in einem bestimmten SDK oder über andere MCP-Revisionen.

### TTL am Draht prüfen: `null` ist nicht „Feld fehlt“

**Quellenstand: 13.12.2026.** In der [experimentellen Tasks-Spezifikation 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/utilities/tasks) muss `tasks/get` die tatsächliche `ttl` ausweisen: eine Dauer in Millisekunden oder explizit `null` für unbegrenzte TTL. Der [C#-SDK-Fix #2067](https://github.com/modelcontextprotocol/csharp-sdk/pull/2067/files) schreibt im älteren Tasks-DTO bei fehlender Dauer `"ttlMs": null` und akzeptiert diesen Wert auch beim Einlesen. Der SDK-Feldname ist nicht mit `ttl` im Wortlaut der älteren Spezifikation gleichzusetzen. Der veröffentlichte [Fix in SDK 2.4.1](https://github.com/modelcontextprotocol/csharp-sdk/releases/tag/v2.4.1) ist daher kein Nachweis vollständiger Interoperabilität mit beliebigen Clients oder für die gesamte Tasks-Erweiterung 2026-07-28; deren [Entwurf](https://tasks.extensions.modelcontextprotocol.io/specification/2026-07-28/tasks) behandelt die nicht-null TTL unter anderem als Grenze für das Beobachten ausstehender Updates.

**Abnahmeidee, nicht ausgeführt:** Eine synthetische Task einmal mit endlicher und einmal ohne konfigurierte TTL abrufen. Am JSON prüfen: Feld im erwarteten Dialekt vorhanden, korrekte Einheit, bei unbegrenzter TTL explizites `null`. Als Gegenprobe das Feld im Testpayload entfernen. Die Prüfung der Feldpräsenz muss anschlagen, auch wenn beide Varianten im typisierten Objekt gleich aussehen. Erst danach Typ-Mapping und Wiederanlauf getrennt prüfen. Unbegrenzte TTL bedeutet nicht, dass die Task einen Neustart überlebt. Das braucht einen Persistenznachweis. [Prüfprinzip im Handbuch, Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md).

### MCP-Werkzeuglisten: Ein leerer Cursor ist nicht das Listenende

**Spezifikation und Quellstand, geprüft am 21.12.2026.** [MCP 2026-07-28: Pagination](https://modelcontextprotocol.io/specification/2026-07-28/server/utilities/pagination#implementation-guidelines) behandelt den Cursor als undurchsichtigen Wert. Ein leeres `nextCursor: ""` muss unverändert in den nächsten Request; erst ohne nicht-null Cursor endet die Liste. `resultType: "complete"` markiert die vollständige Verarbeitung *dieser Antwort*, nicht das Ende der Seitennavigation: Das [offizielle `tools/list`-Beispiel](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#listing-tools) enthält gleichzeitig `resultType: "complete"` und `nextCursor`. Auch eine kleine erste Seite belegt keine vollständige Werkzeugliste.

- **C# SDK 2.5.0:** [`ListToolsAsync` mit RequestOptions](https://github.com/modelcontextprotocol/csharp-sdk/blob/4e4544d127659e0966aeaa404c12932cc0e1572f/src/ModelContextProtocol.Core/Client/McpClient.Methods.cs#L189-L221) sammelt Seiten intern und prüft auf `null`, nicht auf eine leere Zeichenfolge. Der Overload mit [`ListToolsRequestParams`](https://github.com/modelcontextprotocol/csharp-sdk/blob/4e4544d127659e0966aeaa404c12932cc0e1572f/src/ModelContextProtocol.Core/Client/McpClient.Methods.cs#L238-L258) liefert eine Seite.
- **Python SDK 2.4.0:** [`Client.list_tools`](https://github.com/modelcontextprotocol/python-sdk/blob/4e6c17e5f16069c97778cdffe673e6fe2fafcaf7/src/mcp/client/client.py#L1120-L1149) gibt eine Seite zurück. Bei eigener Schleife `if page.next_cursor is None: break` verwenden, nicht `if not page.next_cursor`.
- **TypeScript SDK 2.6.0:** Der [interne Seitendurchlauf](https://github.com/modelcontextprotocol/typescript-sdk/blob/fae78de4b96fac9a5999e8dbbaf089750e60461f/packages/client/src/client/client.ts#L1853-L1879) prüft in der aggregierenden Variante auf `undefined` und hat ein konfigurierbares Seitenlimit. Das ist eine SDK-Eigenschaft, keine Garantie jeder MCP-Integration.

**Synthetische Gegenprobe.** Zwei JSON-Seiten: Die erste liefert `alpha` samt leerem Cursor, die zweite `beta` ohne Cursor. Python und .NET erhalten mit dem jeweiligen Nulltest beide Namen und geben exakt `""` weiter. Die Negativkontrollen `if not cursor` und `string.IsNullOrEmpty(cursor)` stoppen nach `alpha`. Außerdem wurde in beiden Varianten der Einseitenfall ohne Cursor geprüft. Das sind Tests des JSON- und Abbruchvertrags, keine MCP-SDK-, Server- oder Modellläufe.

**Für einen eigenen Host:** Cursor nicht auswerten, normalisieren oder mit Werkzeugberechtigungen verwechseln. Für den gesamten Listenabruf ein Zeit- oder Seitenbudget setzen und eine abgebrochene Liste als unvollständig markieren, statt fehlende Elemente als entfernt zu behandeln. Serverwechsel, Cache-Aktualität und Berechtigung beim späteren Tool-Aufruf getrennt prüfen.


### MCP: JSON-Struktur ist noch kein gültiger UTF-8-Text

**Quellenstand: 29.12.2026.** Beim C# SDK 2.5.0 kann die JSON-Struktur bereits gelesen sein, obwohl ein späterer Zugriff auf einen String oder auf einen Objektschlüssel noch scheitert. Im [gepinnten Servercode](https://github.com/modelcontextprotocol/csharp-sdk/blob/4e4544d127659e0966aeaa404c12932cc0e1572f/src/ModelContextProtocol.Core/Server/McpServerImpl.cs#L309-L346) umfasst der Schutz deshalb sowohl den Zugriff auf `params._meta` als auch die Versionsauswertung. In 2.4.1 fehlte diese Fehlerbehandlung an dieser Stelle. Auch die [Telemetrie-Auswertung](https://github.com/modelcontextprotocol/csharp-sdk/blob/4e4544d127659e0966aeaa404c12932cc0e1572f/src/ModelContextProtocol.Core/McpSessionHandler.cs#L1095-L1112) behandelt nicht lesbare Werte nur als fehlende Tags, statt die eigentliche Fehlerbehandlung zu ersetzen.

**Protokollpolicy bleibt getrennt:** Die [Versionsentscheidung im SDK 2.5.0](https://github.com/modelcontextprotocol/csharp-sdk/blob/4e4544d127659e0966aeaa404c12932cc0e1572f/src/ModelContextProtocol.Core/Server/McpServerImpl.cs#L233-L306) verlangt bei modernem Pfad weiterhin lesbare Versionsmetadaten. Auf dem noch nicht festgelegten Legacy-Pfad kann der SDK-Code dagegen eine nicht lesbare Version ignorieren und warnen. Die [Upstream-Tests](https://github.com/modelcontextprotocol/csharp-sdk/blob/4e4544d127659e0966aeaa404c12932cc0e1572f/tests/ModelContextProtocol.Tests/Server/UnreadablePeerJsonTests.cs#L75-L126) unterscheiden entsprechend eine reguläre Legacy-Antwort und `InvalidParams` auf dem modernen Pfad. Das sind gelesene Upstream-Tests, keine eigenen SDK-Laufzeittests. Die [MCP-Versionierungsregeln 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning) verlangen eine deklarierte Revision pro Anfrage.

**Eigene Laufzeitprobe:** .NET 10.0.404 SDK, Linux x64; `System.Text.Json.Nodes.JsonNode.Parse(byte[])` und anschließend expliziter String-Zugriff. Python prüft dieselben synthetischen Bytes strikt vor `json.loads`. Bei beiden werden die erwarteten Ergebnisse tatsächlich geprüft:

| Fall | .NET Struktur | .NET Zugriff | Strikte UTF-8-Prüfung (.NET/Python) |
| --- | --- | --- | --- |
| Normale Revision und gültiger Unicode-Text (2 Fälle) | OK | Text unverändert | OK |
| Feld fehlt / ist Zahl (2 Fälle) | OK | Kein String | OK |
| Nicht dekodierbarer String-Wert | OK | InvalidOperationException | Abgelehnt |
| Nicht dekodierbarer Schlüssel im verschachtelten Objekt | OK | InvalidOperationException | Abgelehnt |
| Nicht dekodierbarer Schlüssel im äußeren Objekt | OK | InvalidOperationException | Abgelehnt |

Die letzte Zeile ist wichtig: Schon beim Nachschlagen eines anderen Schlüssels kann der Zugriff scheitern. Die Probe belegt weder einen Netzwerktransport noch eine MCP-Sicherheitslücke, und der Unicode-Text im Beispiel ist keine unterstützte MCP-Revision.

**Praxis:** Bei einem eigenen Byte-Transport die begrenzte Eingabe vor der JSON- und fachlichen Validierung strikt als UTF-8 dekodieren; fehlende, nicht unterstützte und nicht lesbare Protokollversionen getrennt bewerten. Telemetrie darf weder einen Aufruf autorisieren noch eine notwendige Ablehnung verhindern. Wenn eine moderne Revision vorgeschrieben ist, einen Legacy-Fallback nicht stillschweigend als Erfolg behandeln. [Reproduktionscode mit sieben Fällen je Sprache](../../beispiele/mcp-json-decode/README.md).


## Praxisprobe: Ein Tool-Guard kann vor seinem Aufruf scheitern

Die [bisherige Unicode-Probe](../agentic/tool-calling-kleine-modelle.md) trennt gültige JSON-Bytes von dekodierten String-Werten. Nach [RFC 8259 § 8.2](https://www.rfc-editor.org/rfc/rfc8259#section-8.2) sind isolierte Surrogat-Escapes trotz zulässiger JSON-Grammatik nicht interoperabler Unicode-Text. Jetzt prüfen wir zusätzlich, **ob eine eigene Tool-Grenze diese fehlerhaften Werte über die reale SDK-Verbindung überhaupt erreicht**. Das entscheidet darüber, ob der Host einen fachlichen Tool-Fehler erzeugen kann oder bereits die Protokollschicht antwortet.

**Quellenstand 29.12.2026:** C# SDK 2.4.1, Commit [668a3f81](https://github.com/modelcontextprotocol/csharp-sdk/tree/668a3f817e379f3b74353328ea75b9ac476c56eb). Der [Tool-Dispatch](https://github.com/modelcontextprotocol/csharp-sdk/blob/668a3f817e379f3b74353328ea75b9ac476c56eb/src/ModelContextProtocol.Core/Server/McpServerImpl.cs#L1603-L1646) bindet typisierte MCP-Parameter und ruft anschließend den passenden Tool-Handler auf. Die [SDK-Fehlerabbildung](https://github.com/modelcontextprotocol/csharp-sdk/blob/668a3f817e379f3b74353328ea75b9ac476c56eb/src/ModelContextProtocol.Core/McpSessionHandler.cs#L297-L321) stellt für sonstige Ausnahmen eine generische interne Fehlermeldung bereit. Aus diesen Stellen allein lässt sich nicht ableiten, an welcher konkreten Dekodierungszeile ein bestimmtes Escape scheitert. Deshalb misst die folgende Probe zusätzlich den tatsächlichen Eintritt in den eigenen Guard.

**Eigene Laufzeitprobe:** Linux x64, .NET SDK 10.0.404, ModelContextProtocol.Core 2.4.1 (Locked Restore). Der Python-Client startet den schon vorhandenen kleinen C#-STDIO-Server in frischen temporären Arbeitsordnern. Er schickt die originalen ASCII-JSON-Escapes ohne Normalisierung. Drei Varianten nutzen dasselbe veröffentlichte Tool-Schema: nur Schema, bisheriger Host-Guard und ein explizit gewählter strengerer Guard. Letzterer setzt pro erreichtem Tool-Aufruf eine feste Diagnosemarke auf stderr (kein Eingabewert), prüft dekodierbaren Text und verweigert im Beispiel auch Kontrollzeichen. Jeder Prüffall enthält anschließend einen gültigen Kontrollaufruf. Die Zahl der Eintrittsmarken trennt den ersten Aufruf vom bekannten gültigen Folgeaufruf.

| Rohe Eingabe | Schema-only und bisheriger Guard | Strenger Guard | Erster Aufruf erreicht den strengen Guard? |
| --- | --- | --- | --- |
| Normales ASCII, escaped ASCII, BMP-Zeichen, vollständiges Surrogatpaar (4 Fälle) | Tool-Erfolg | Tool-Erfolg | Ja |
| Isoliertes oberes oder unteres Surrogat im Wert (2 Fälle) | JSON-RPC -32603 | JSON-RPC -32603 | Nein |
| Isoliertes Surrogat im Argumentnamen | JSON-RPC -32603 | JSON-RPC -32603 | Nein |
| Escaped NUL (dekodiertes Kontrollzeichen) | Tool-Erfolg | Fachlicher Tool-Fehler | Ja |

In allen sechs fehlerhaften Basiskombinationen und auch im strengen Modus war die JSON-RPC-Fehlermeldung allgemein (An error occurred.), ohne zusätzliche Fehlerdaten. Im strengen Modus wurde bei den drei nicht dekodierbaren Fällen nur **eine** Eintrittsmarke geschrieben: die des gültigen Folgeaufrufs. Beim escaped NUL waren es zwei Marken; der erste Aufruf wurde also tatsächlich im Guard geprüft. Alle 24 Folgeaufrufe antworteten erfolgreich, alle Prozesse endeten mit Exitcode 0. Die ersten beiden Varianten schrieben nichts auf stderr; der dritte Modus schrieb ausschließlich die erwarteten festen Eintrittsmarken. Der erste Versuch hatte falsch erwartet, dass der neue Guard auch die isolierten Escapes selbst in einen Tool-Fehler umwandelt; die instrumentierte Gegenprobe widerlegt diese Annahme.

**Einordnung:** Ein Tool-Schema oder ein Guard schützt nur den tatsächlich erreichbaren Verarbeitungsschritt. Ungültige Escapes können vor der Tool-Ausführung abgefangen werden, während dekodierte, aber fachlich unerwünschte Zeichen eine explizite Feldpolicy erfordern. Ein Kontrollzeichen ist nicht grundsätzlich ein ungültiges Unicode-Zeichen; seine Ablehnung ist hier bewusst ein Fachvertrag. Prüfe sowohl die rohe Transport-/Protokollgrenze als auch die konkrete Tool-Validierung und den Zustand nach dem Fehler. Gebe keine rohen privaten Argumente, Stacktraces oder Diagnosen an den Client weiter. Ein JSON-RPC-Fehler, ein Tool-Fehler und ein Transportabbruch sind keine austauschbaren Erfolgs-/Fehlersignale. Der getestete Server gibt lediglich fixture-ok zurück; keine realen Daten oder Seiteneffekte, kein HTTP, keine Authentisierung, keine Modell- oder Fremd-SDK-Ausführung. Andere Transportwrapper oder SDK-Versionen können anders reagieren.

[Erweiterte ausführbare Probe und Ergebnisdatei](../../beispiele/mcp-werkzeugvertrag/README-unicode.md). Sie ist eine Ergänzung der bisherigen [Werkzeugvertragsprobe](#praxisprobe-ein-veröffentlichtes-tool-schema-setzt-sich-nicht-selbst-durch); die bestehenden beiden Protokollvarianten wurden erneut getrennt geprüft.
