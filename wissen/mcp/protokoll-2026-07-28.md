---
title: "MCP 2026-07-28: Protokollzustand und Anwendungszustand trennen"
kind: guide
updated: 2026-12-08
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

## SDK-Regression: `required` und `null` sind unterschiedliche Aussagen

**Quellenbefund (06.12.2026):** [C# SDK 2.4.1](https://github.com/modelcontextprotocol/csharp-sdk/releases/tag/v2.4.1) korrigiert laut [Änderung #2067](https://github.com/modelcontextprotocol/csharp-sdk/pull/2067) die Null-Serialisierung benutzerdefinierter Payloads. Unter 2.4.0 konnte ein erforderliches, nullable Feld aus `structuredContent` fehlen. In JSON Schema besagt `required`, dass der Schlüssel vorhanden sein muss; der Typ `["string", "null"]` erlaubt zusätzlich den Wert `null`. Laut [MCP-Toolspezifikation](https://modelcontextprotocol.io/specification/2026-07-28/server/tools) muss strukturiertes Output dem deklarierten Schema entsprechen. Der Patch ändert laut Release Notes auch andere Serialisierungsfälle; Annotations, Resource-Icons, Sampling und Tasks wurden in dieser Probe nicht getestet.

**Eigener A/B-Versuch:** Linux x86_64, .NET SDK 10.0.404, reales `ModelContextProtocol.Core` 2.4.0 bzw. 2.4.1, gleiche C#-Fixture und fest gepinnte Protokollrevision 2026-07-28. Der SDK-Client startet je einen lokalen STDIO-Server, ruft die Werkzeugliste ab und führt drei rein synthetische, lesende Tools aus. Keine HTTP- oder Modellanbindung. Abnahme prüft den angekündigten erforderlichen Namen und Typ sowie die tatsächliche Anwesenheit und Art des JSON-Werts. Das ist eine gezielte Vertragsprüfung, kein allgemeiner JSON-Schema-Validator.

| Fall (`note` im Schema stets erforderlich und nullable) | 2.4.0 | 2.4.1 |
| --- | --- | --- |
| Rückgabe `null`, SDK-Standard | Schlüssel fehlt; widerspricht der Ankündigung. | `"note": null`; Vertrag in diesem Fall erfüllt. |
| Rückgabe `"ok"` | Schlüssel vorhanden, Wert stimmt. | Gleiches Ergebnis. |
| Eigene Serializer-Option `WhenWritingNull` | Schlüssel fehlt wie vorgegeben, Schema verlangt ihn weiterhin. | Schlüssel fehlt weiterhin; SDK-Update korrigiert diese explizite Konfiguration nicht. |

Locked Restore mit Audit und beide Release-Builds ohne Warnung/Fehler in der Probe. Wiederholte Läufe lieferten je Version die gleiche JSONL-Ausgabe. Die Erwartung „Standard schreibt erforderliches null“ wurde auf 2.4.0 bewusst als Negativkontrolle ausgeführt und schlug an genau dieser Assertion fehl. [Reproduktionscode](../../beispiele/mcp-null-vertrag/Program.cs), mit exakt gepinnten Paketversionen und Lockfiles. SDK-Lizenz: [MIT](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/LICENSE).

~~~sh
cd beispiele/mcp-null-vertrag
dotnet restore old/Probe.csproj --locked-mode
dotnet restore new/Probe.csproj --locked-mode
dotnet build old/Probe.csproj -c Release --no-restore -warnaserror
dotnet build new/Probe.csproj -c Release --no-restore -warnaserror
dotnet old/bin/Release/net10.0/Probe.dll omits
dotnet new/bin/Release/net10.0/Probe.dll writes
~~~

**Konsequenz:** Bei einem Versionswechsel nicht bei „MCP verbunden“ oder „Tool aufrufbar“ stehen bleiben. Separat Transport/Revision, angekündigtes Output-Schema und konkrete Wire-Payload prüfen. Tests für fehlend, explizit `null` und konkreten Wert getrennt schreiben; ein erfolgreich deserialisiertes C#-Objekt kann diesen Unterschied verdecken. Entferne einen lokalen Null-Workaround erst, nachdem die echten Tool-JSONs dessen Zwecklosigkeit zeigen; wenn ein Schlüssel absichtlich optional ist, müssen Serializer und veröffentlichtes Schema dieselbe Absicht ausdrücken. HTTP, Legacy-Verhandlung, gemischte SDK-Paare und fremde Clients bleiben offen.

## Praxisprobe: Ein veröffentlichtes Tool-Schema setzt sich nicht selbst durch

**Befund:** Im C# SDK 2.4.1 liefern zwei Tools bei `tools/list` dasselbe geschlossene Input-Schema (`additionalProperties: false`, Pflichtfelder `query` und `limit`, Limit 1–50). Trotzdem akzeptiert der gewöhnliche SDK-Bindepfad im Versuch einen unnötigen Schlüssel. Ein Fehlerobjekt, das der Handler nur als **Text** zurückgibt, erscheint außerdem als erfolgreicher Toolaufruf. Weder Verhalten bedeutet, dass zusätzliche Angaben zu einer Berechtigung werden; der Server muss den tatsächlichen Vertrag durchsetzen.

**Ausgeführter Vergleich:** Reales `ModelContextProtocol.Core` 2.4.1, Linux x64, .NET SDK 10.0.404, Python 3.12.16; Revision 2026-07-28 bei jeder Anfrage, kein Modell und kein Netzwerk. Ein unabhängiger Client kontrolliert die JSON-RPC-STDIO-Pipe ohne vorgezogene Schema-Validierung. `schema_only` bindet eine normale C#-Funktion; `host_checked` prüft die tatsächliche Argumentliste in einem `DelegatingMcpServerTool`, bevor es den Handler ausführt. Beide schreiben nur feste synthetische Antworten.

| Fall | Nur veröffentlichtes Schema | Explizite Hostprüfung |
| --- | --- | --- |
| Gültiges `query`, `limit: 10` | `fixture-ok` | `fixture-ok` |
| Zusätzlicher unbekannter Schlüssel | Aufruf erfolgreich, Schlüssel ignoriert | Tool-Fehler, `isError: true` |
| `limit: 51` | JSON-Fehlertext im **erfolgreichen** Toolresultat | Tool-Fehler, `isError: true` |
| `limit` fehlt | SDK-Binder meldet generischen Tool-Fehler | Tool-Fehler mit festem, hilfreichem Hinweis |

Ein Request ohne Protokollrevision scheitert separat auf JSON-RPC-Ebene (`-32602`), nicht als Tool-Fehler. STDIO beendet sich nach EOF mit Exitcode 0; das isolierte Arbeitsverzeichnis blieb leer. Zwei Durchläufe und der Lauf nach Rücknahme einer Fehlmutation lieferten [byteidentische Ergebnisse](../../beispiele/mcp-werkzeugvertrag/erwartet.json), SHA-256 `77deff3ddd7ca73a69967617aff04a4ae55660d9b8d5a8b4a0006732968de0da`. Beim Entfernen der Prüfung auf zusätzliche Schlüssel schlug das Orakel fehl. Locked Restore mit strengem transitivem Audit und Release Build ohne Warnungen ausgeführt. Nur diese SDK-/Transport-Kombination geprüft; keine allgemeine Aussage über Schema-Validatoren, JSON-Zahlenkonvertierung, Rechte, Modellqualität oder produktive Isolation.

**Konsequenz:** Drei Dinge separat abnehmen: publiziertes Schema, tatsächliche Annahme durch den Adapter und Fehler auf dem Draht. Bei einem Fehler in vom Modell korrigierbaren Argumenten `isError: true` samt begrenztem Hinweis statt verschachteltem Erfolgstext verwenden; Protokollfehler bleiben davon getrennt. Das Schema hilft Client und Modell bei der Eingabe, ist aber keine serverseitige Policy. Host oder Anwendungsdienst prüfen Rechte und Zustandsübergänge weiterhin unabhängig. Der eng zugeschnittene Argument-Guard ist kein generischer JSON-Schema-Validator; mit vielen Tools stattdessen eine gemeinsame, getestete Validierungsgrenze verwenden.

[Quellcode](../../beispiele/mcp-werkzeugvertrag/Program.cs) · [Drahtprotokoll-Prüfung](../../beispiele/mcp-werkzeugvertrag/probe.py) · [MCP 2026-07-28: Error Handling](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#error-handling) · [C# SDK 2.4.1: Tool-Bindung](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/src/ModelContextProtocol.Core/Server/McpServerTool.cs) · [Handbuch Kap. 6.3: Adapter validiert vor Fachlogik](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/03_C%23-Server.md).

```sh
cd beispiele/mcp-werkzeugvertrag
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
python3 probe.py "$(command -v dotnet)" > beobachtet.json
diff -u erwartet.json beobachtet.json
```

## Praxisprobe: Dasselbe Tool in zwei Protokollgenerationen

**Frage:** Kann eine Host-Migration das fachliche Tool unverändert lassen und die Protokollpolicy bewusst setzen? [MCP 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/lifecycle) startet mit `initialize` und `notifications/initialized`, [MCP 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning) sendet Versionsmetadaten pro Anfrage. Im [C# SDK 2.4.1](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/src/ModelContextProtocol.Core/Server/McpServerOptions.cs#L33-L55) ist eine gesetzte `ProtocolVersion` ein Pin; `null` unterstützt beide Generationen. Der Begriff „modern“ bezeichnet hier die gewählte Protokollrevision 2026-07-28, keine Aussage über spätere Versionen.

**Ausgeführt:** Linux x64, .NET SDK 10.0.404, Python 3.12.16, `ModelContextProtocol.Core` 2.4.1, gleiche C#-Toolimplementierung und derselbe Raw-JSON-RPC-Treiber auf echten STDIO-Pipes. Jeder Fall startet einen neuen Kindprozess in einem leeren temporären Verzeichnis. Der neuere Client beginnt direkt mit `tools/list` inklusive `_meta`; der Legacy-Client führt den Handshake aus und verwendet anschließend denselben fachlichen Auftrag. Kein Port, Modell oder externes Ziel.

| Serverpolicy | Client 2025-11-25 | Client 2026-07-28 |
| --- | --- | --- |
| Gepinnt auf 2025-11-25 | Handshake und Tool erfolgreich | Protokollfehler `-32022` beim ersten Request |
| Gepinnt auf 2026-07-28 | Protokollfehler `-32022` bei `initialize` | Tool ohne Handshake erfolgreich |
| Dual-era explizit aktiviert (`null`) | Handshake und Tool erfolgreich | Tool ohne Handshake erfolgreich |

In allen **vier kompatiblen Paaren** war das angekündigte Tool-Schema strukturell identisch; gültiger Aufruf lieferte `fixture-ok`, ein zusätzlicher Schlüssel ergab `isError: true`. Beide inkompatiblen Paare scheiterten vor dem Tool. Beide finalen Läufe waren bytegleich, [Messdaten](../../beispiele/mcp-werkzeugvertrag/protokollmatrix-erwartet.json), SHA-256 `9c8d179816540c584013ed896efda4e228fa075079695d112ecbf164cfd93ac5`. **Rote Kontrolle:** Modernen Pin im lokalen Labor auf `null` setzen. Der Legacy-Handshake kam dann durch und die Matrix scheiterte am erwarteten Protokollfehler. Nach sauberem Neubau blieb auch die ursprüngliche Modern-only-Werkzeugprobe bytegleich.

**Konsequenz:** Protokollpolicy ausdrücklich konfigurieren und die beabsichtigte Ablehnung **ebenso** testen wie die kompatiblen Paare. Ein vom Client gewünschter Fallback darf nicht unbemerkt die Hostpolicy aufweichen. Wenn ältere Clients unterstützt werden sollen, denselben fachlichen Test in beiden Modi ausführen, statt Fachlogik oder Rechte zu duplizieren. Das Labor prüft getrennte neue Verbindungen mit einer SDK-Version, keinen Generationswechsel auf derselben Pipe, kein HTTP/SSO und keine Interoperabilität mit realen Fremdclients. Es ergänzt die Diagnose in [Handbuch Kap. 6.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md); keine Handbuchänderung erforderlich.

```sh
cd beispiele/mcp-werkzeugvertrag
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
python3 protokollmatrix.py "$(command -v dotnet)" > matrix.json
diff -u protokollmatrix-erwartet.json matrix.json
```

## Quellen

- [MCP: Release-Ankündigung 2026-07-28](https://blog.modelcontextprotocol.io/posts/2026-07-28/)
- [MCP: Spezifikation 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28)

## HTTP-Praxisprobe: Automatische Verbindung kann die Revision wechseln

**Frage:** Dieselbe URL und ein erfolgreicher Toolaufruf beweisen nicht, dass die beabsichtigte MCP-Revision benutzt wird. Wie wirken sich die HTTP-Session-Policy des Servers und der Versionspin des Clients gemeinsam aus?

**Gemessen am 08.12.2026:** [Ausführbare Matrix](../../beispiele/mcp-http-session-matrix/Program.cs) mit SDK 10.0.404, Linux x64, gelocktem `ModelContextProtocol.AspNetCore` 2.4.1 (auch überprüfter stabiler [Upstream-Stand](https://github.com/modelcontextprotocol/csharp-sdk/releases/tag/v2.4.1)). Echter Kestrel-Loopback ohne TLS, Proxy, Weiterleitungen oder externen Dienst. Alle Zeilen verwenden dasselbe feste, lesende Tool. Pro Modus drei SDK-Clientprofile, ohne expliziten Protokollpin am Server. In erfolgreichen Fällen prüfen wir verhandelte Version, sichtbare Client-Session-ID und exakte Toolantwort `fixture-ok`.

| C#-SDK-Servermodus | Client fest 2025-11-25 | Client fest 2026-07-28 | Client ohne Versionspin |
| --- | --- | --- | --- |
| `Stateless` | 2025-11-25, keine Session-ID | 2026-07-28, keine Session-ID | 2026-07-28, keine Session-ID |
| `Stateful` | 2025-11-25, Session-ID vorhanden | vom SDK abgelehnt | 2025-11-25, Session-ID vorhanden |
| `StatefulForInitializeClients` | 2025-11-25, Session-ID vorhanden | 2026-07-28, keine Session-ID | 2026-07-28, keine Session-ID |

**Nachweis:** Strenger Locked Restore mit transitivem Audit und Release Build ohne Warnungen; zwei Läufe und Kontrolllauf nach sauberem Neuaufbau bytegleich zu [`erwartet.txt`](../../beispiele/mcp-http-session-matrix/erwartet.txt) (SHA-256 `89008c355b136818e19f48ba8a866c1f0db9e65cce93c1ae1d65fad04432e85a`). Negativkontrolle: Hybrid-Modus testweise durch `Stateful` ersetzen; der gepinnte moderne Client scheitert. Wir beobachten die SDK-Ablehnung, nicht den rohen HTTP-Fehlercode. Dies ist ein Test beider Seiten **desselben** SDKs, keine Fremdclient-Interoperabilität und kein Nachweis zu Authentisierung, SSE-Abbruch, Proxybetrieb oder Durchsatz.

```sh
cd beispiele/mcp-http-session-matrix
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet bin/Release/net10.0/Probe.dll > beobachtet.txt
diff -u erwartet.txt beobachtet.txt
```

**Konsequenz:** Verhandelte Revision und Session-Policy als sichtbares Integrationsergebnis erfassen. Bei verbindlicher moderner Revision den Client pinnen und eine Ablehnung als Konfigurationsfehler behandeln; automatischen Fallback nur bewusst erlauben. Wenn genau die ältere Session-Funktionalität und zugleich moderne Anfragen nötig sind, den Hybridmodus separat prüfen. Auch dann dürfen Projektzustand, Rechte und Freigaben nicht in einer Http-Session aufgehen. Der fehlende GET-Stream und die neue Rolle von POST für moderne Anfragen stehen in der [Transportspezifikation 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http); das konkrete Modusverhalten im [C# SDK 2.4.1](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/src/ModelContextProtocol.AspNetCore/HttpServerSessionMode.cs). Das ergänzt [Handbuch Kap. 6.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md) um die gemessene Betriebsoption für Alt- und Neuanfragen auf demselben Endpunkt.

## .NET 11: Eine Servervorlage ist keine Zugriffskontrolle

**Quellenstand: 09.12.2026.** [Microsofts .NET-11-Ankündigung vom 10.11.2026](https://devblogs.microsoft.com/dotnet/announcing-dotnet-11/) bestätigt, dass das SDK die Vorlage `mcpserver` bündelt. `dotnet new mcpserver -o MyMcpServer` benötigt damit kein separat installiertes Template-Paket. Das erzeugte Projekt nutzt weiterhin das MCP-C#-SDK. Der [ältere Quickstart](https://learn.microsoft.com/dotnet/ai/quickstarts/build-mcp-server) beschreibt den separaten Installationsweg mit `Microsoft.McpServer.ProjectTemplates`; beide Anleitungen beziehen sich auf unterschiedliche Ausgangslagen. Die Bündelung allein ist kein Grund, eine .NET-10-LTS-Anwendung für einen MCP-Adapter zu migrieren.

| Ebene | Aufgabe | Was sie nicht ersetzt |
|---|---|---|
| SDK-Vorlage | Projekt und Beispiel-Tool erzeugen; per `[McpServerTool]` registrierte Methoden können vorhandene Anwendungsdienste aufrufen. | Auswahl, Eingabeprüfung und fachliche Wirkung des Tools. |
| Streamable HTTP | `MapMcp().RequireAuthorization()` bindet eine ASP.NET-Core-Policy an den MCP-Endpunkt. Ein JWT-Bearer-Handler passt zu JWT Access Tokens; der Server prüft insbesondere, ob das Token für diese Ressource ausgestellt wurde. | OAuth-Discovery und eine Entscheidung pro Tool und Datensatz. |
| OAuth-Discovery | Protected Resource Metadata nennt den zuständigen Autorisierungsserver; der Client holt das Token dort. Die MCP-Spezifikation schreibt keinen Anbieter wie Entra ID vor. | Die Policy des MCP-Servers oder die Rechte im Fachservice. |
| Tool und Daten | Das [C#-SDK dokumentiert Autorisierungsfilter](https://github.com/modelcontextprotocol/csharp-sdk/blob/main/docs/concepts/filters.md) für Tool-Metadaten. Der Anwendungsdienst prüft zusätzlich anhand der authentifizierten Identität, ob die angefragten Daten und die Operation für sie freigegeben sind. | Eine Freigabe allein aus dem vom Modell gelieferten Argument. |

**Einordnung:** Bei einer bestehenden Anwendung kann MCP eine dünne Adapterschicht bleiben: Ein Tool ruft etwa den vorhandenen lesenden Lieferstatus-Dienst auf. Die Fachlogik und Datenberechtigungen bleiben dort; ein gültiges Token allein garantiert noch keinen Zugriff auf die konkrete Bestellung. Belege: [Offizielles ASP.NET-Core-Beispiel für geschütztes MCP](https://github.com/modelcontextprotocol/modelcontextprotocol/blob/main/docs/docs/2026-07-28/tutorials/security/authorization.mdx), [MCP-Autorisierung der Revision 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization). Dieser Nachtrag ist eine Quellenprüfung, kein eigener .NET-11-Build oder OAuth-Interoperabilitätstest. Er ändert nichts an bestehenden STDIO-Proben oder deren Grenzen. [Nachverfolgung](https://github.com/MaikHo/AI-KnowledgeBase/issues/25).

## Hugging Face MCP: Tool-Liste, Freigabe und Ergebnis sind getrennt

**Quellenreview, 09.12.2026:** [Hugging Face MCP Server, Quellstand `6251a22d`](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/README.md), [MIT](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/LICENSE). Oberfläche zum Hugging Face Hub und zu angebundenen Tools, kein Offline-Dokumentenserver. Nicht verbunden oder ausgeführt; keine Tokens, API-Anfragen an einen MCP-Endpunkt oder Upstream-Tool-Aufrufe.

- **Tools passend zur Identität registrieren.** Die [Server-Factory](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/mcp-server.ts#L320-L381) berechnet die Fähigkeiten des Aufrufers, wählt vor der Registrierung ein Tool-Set und lässt serverseitig deaktivierte Tools weg. Die [Upstream-Testdatei](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/test/server/immutable-tool-registration.test.ts#L47-L72) prüft in einem Beispiel die sichtbare Liste, serverseitig deaktivierte Tools und `listChanged: false`. Quellcodebefund, keine eigene Testausführung. Für .NET: nur geeignete Werkzeuge veröffentlichen, ihre Aufrufberechtigung und die aktuelle Zugriffsberechtigung für das konkrete Objekt im Use Case trotzdem erneut prüfen. Eine alte Tool-Liste darf bei Rechteentzug kein Zugriffsschlüssel sein.
- **Hinweise fremder Tools konservativ behandeln.** Der [Metadaten-Adapter](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/utils/remote-tool-annotations.ts#L1-L23) meldet ungeprüfte Upstream-Tools nicht als lesend/idempotent; er verwendet konservative Hinweise für potenziell verändernde und externe Wirkungen. Die Hinweise helfen dem Client bei seiner Darstellung, erteilen aber keine Rechte und erzwingen keinen Schreibschutz. Keine Sicherheitsfreigabe daraus ableiten, dass ein fremder Server sich als read-only einstuft.
- **HTTP-Erfolg ist kein Tool-Erfolg.** Der [HTTP-Transport](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/transport/stateless-http-transport.ts#L395-L434) erkennt sowohl JSON-RPC-Fehler als auch `result.isError`; die [Fehlermetadaten](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/mcp/src/types/tool-result.ts#L1-L36) trennen stabile Kategorien von Rohtext. Für einen eigenen Host Transport, MCP-Ergebnis und bestätigten fachlichen Effekt getrennt protokollieren. Lieferausfall bei der Identitätsprüfung und ungültige Anmeldedaten sind ebenfalls unterschiedliche Zustände (vgl. [401/503 im Transport](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/transport/base-transport.ts#L417-L445)).
- **Katalog-Cache ist keine Autorität.** Der [versionsgebundene Transport](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/transport/stateless-http-transport.ts#L1063-L1090) nutzt einen Fähigkeitsfingerabdruck für Definitionsprüfungen. Auch bei [protokollseitigen Cache-Hinweisen](https://blog.modelcontextprotocol.io/posts/2026-07-28/) Tool-Liste und Ressourcenzugriff getrennt halten: Cache privat, an Berechtigungs-/Konfigurationsstand gebunden; aktuelle Rechte bei Ausführung immer serverseitig prüfen.

**Abnahmevorschlag (nicht ausgeführt):** Synthetischer C#-MCP-Server mit zwei Testidentitäten und einem lesenden Tool. Nur die zulässige Identität bekommt das passende Tool; nach Rechteentzug schlägt auch die Ausführung aus einer zuvor geladenen Tool-Liste fehl. Ein vom Stub als read-only bezeichnetes Fremdtool gewinnt keine Rechte. Ein HTTP-200 mit `isError: true` wird als fehlgeschlagener Tool-Aufruf erfasst. Kein Bedarf, dafür einen externen Dienst anzubinden.

## OpenCode: MCP-Pooling ist keine Workspace-Freigabe

**Fakten, geprüft am 09.12.2026:** [OpenCode v2.5.0](https://github.com/anomalyco/opencode/releases/tag/v2.5.0) teilt bei Remote-MCP standardmäßig Verbindung und Tool-Katalog zwischen gleich konfigurierten Verzeichnissen, wenn die Verbindung MCP 2026-07-28 aushandelt. `pool: false` schaltet die Wiederverwendung je Server aus; Legacy-Verbindungen werden nicht geteilt. Bei lokalen Prozessservern ist Pooling dagegen standardmäßig aus. [Versionierte Doku](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/services/site/src/docs/content/mcp-servers.mdx#L363-L389), [Upstream-Testmatrix](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/test/mcp/capability.test.ts#L24-L49).

**Quellcodebefund:** Der Remote-Pool-Schlüssel berücksichtigt URL, Fingerprint der Header, OAuth-Konfiguration, aktive OAuth-Credential-ID, Protokoll und Timeouts. Der Projektpfad selbst ist keine Komponente dieses Schlüssels. Eine geteilte Verbindung hat laut Doku keine Roots. Das bedeutet nicht, dass OpenCode bei Tools bereits fachliche Projektzuständigkeit nachweist: Eine Verbindungsidentität darf nicht allein entscheiden, welche Projektdaten ein konkreter Aufruf erhält. [Pool-Schlüssel](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/src/mcp/pool.ts#L67-L126), [Auswahl der Zugangsdaten](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/src/mcp/index.ts#L977-L1003).

**Konsequenz für einen .NET-Host:** Verbindung nur wiederverwenden, wenn Transportprofil und Sicherheitskontext dazu passen. Effektive Rechte beim einzelnen Aufruf weiterhin anhand von Benutzer, Projekt, Aktion und Ressource prüfen; ein vom Modell geliefertes Projektfeld ist für sich keine Autorisierung. Falls ein Dienst nur einen impliziten Verzeichniszustand unterstützt, ist `pool: false` eine Kompatibilitätsmaßnahme, kein Ersatz für diese Prüfung. Anschluss im Handbuch: [Kap. 6.3, C#-Status-Tool](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/03_C%23-Server.md) und [Kap. 6.6, Berechtigungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/06_Berechtigungen.md).

**Abnahmeentwurf:** Mit einem synthetischen MCP-Server und zwei geöffneten Verzeichnissen je einen erlaubten Statusaufruf durchführen. Bei identischer Konfiguration und moderner Revision muss der Test ein gemeinsames Connection-Setup beobachten; bei `pool: false`, Legacy oder unterschiedlichen Zugangsdaten getrennte Setups. Unabhängig davon muss ein Zugriff auf ein nicht freigegebenes Projekt auch bei wiederverwendeter Verbindung abgewiesen werden. Verbindung und Tool-Ergebnis getrennt beobachten; keine Tokens protokollieren. Upstream-Testfälle gelesen, nicht selbst ausgeführt.
