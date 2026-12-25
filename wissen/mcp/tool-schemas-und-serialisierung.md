---
title: "MCP-Tool-Schemas und Serialisierung"
kind: guide
updated: 2026-12-25
tags: [mcp, json-schema, dotnet, testing]
description: "C#-Proben trennen Tool-Ankündigung, tatsächliches Wire-JSON und serverseitige Validierung."
---

# MCP-Tool-Schemas und Serialisierung

Ein angekündigtes Schema ist erst dann belastbar, wenn der Server seine Ein- und Ausgabeverträge am tatsächlichen JSON überprüft. Die Labore und ein überprüfter Projektbefund zeigen unterschiedliche Bruchstellen.

## SDK-Regression: `required` und `null` sind unterschiedliche Aussagen

**Quellenbefund (06.12.2026):** [C# SDK 2.4.1](https://github.com/modelcontextprotocol/csharp-sdk/releases/tag/v2.4.1) korrigiert laut [Änderung #2067](https://github.com/modelcontextprotocol/csharp-sdk/pull/2067) die Null-Serialisierung benutzerdefinierter Payloads. Unter 2.4.0 konnte ein erforderliches, nullable Feld aus `structuredContent` fehlen. In JSON Schema besagt `required`, dass der Schlüssel vorhanden sein muss; der Typ `["string", "null"]` erlaubt zusätzlich den Wert `null`. Laut [MCP-Toolspezifikation](https://modelcontextprotocol.io/specification/2026-07-28/server/tools) muss strukturiertes Output dem deklarierten Schema entsprechen. Der Patch ändert laut Release Notes auch andere Serialisierungsfälle; Annotations, Resource-Icons, Sampling und Tasks wurden in dieser Probe nicht getestet.

**Eigener A/B-Versuch:** Linux x86_64, .NET SDK 10.0.404, reales `ModelContextProtocol.Core` 2.4.0 bzw. 2.4.1, gleiche C#-Fixture und fest gepinnte Protokollrevision 2026-07-28. Der SDK-Client startet je einen lokalen STDIO-Server, ruft die Werkzeugliste ab und führt drei rein synthetische, lesende Tools aus. Keine HTTP- oder Modellanbindung. Abnahme prüft den angekündigten erforderlichen Namen und Typ sowie die tatsächliche Anwesenheit und Art des JSON-Werts. Das ist eine gezielte Vertragsprüfung, kein allgemeiner JSON-Schema-Validator.

| Fall (`note` im Schema stets erforderlich und nullable) | 2.4.0 | 2.4.1 |
| --- | --- | --- |
| Rückgabe `null`, SDK-Standard | Schlüssel fehlt; widerspricht der Ankündigung. | `"note": null`; Vertrag in diesem Fall erfüllt. |
| Rückgabe `"ok"` | Schlüssel vorhanden, Wert stimmt. | Gleiches Ergebnis. |
| Eigene Serializer-Option `WhenWritingNull` | Schlüssel fehlt wie vorgegeben, Schema verlangt ihn weiterhin. | Schlüssel fehlt weiterhin; SDK-Update korrigiert diese explizite Konfiguration nicht. |

Locked Restore mit Audit und beide Release-Builds ohne Warnung/Fehler in der Probe. Wiederholte Läufe lieferten je Version die gleiche JSONL-Ausgabe. Die Erwartung „Standard schreibt erforderliches null“ wurde auf 2.4.0 bewusst als Negativkontrolle ausgeführt und schlug an genau dieser Assertion fehl. [Reproduktionscode](../../beispiele/mcp-null-vertrag/Program.cs), mit exakt gepinnten Paketversionen und Lockfiles. Lizenzstand: Die [Lizenzdatei am C#-SDK-Tag 2.4.1](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/LICENSE) beschreibt einen Übergang von MIT zu Apache-2.0 mit getrennten Dokumentationsbedingungen; konkrete Paket- und Dateilizenzen separat prüfen.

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

## Praxisbefund: Doppelte JSON-Namen vor der SDK-Bindung prüfen

Der geschlossene Vertrag aus dem vorherigen Labor reicht nicht aus, wenn die deserialisierte Argumentliste bereits mehrdeutig war. Im öffentlichen [B-Studio-Integrationsstand vom 25.12.2026](https://github.com/MaikHo/MaiksB-Studio/pull/254) wurde das mit dem echten lokalen STDIO-Programm und dem fest gepinnten C# MCP SDK 2.4.1 nachgewiesen. Die Tests verwenden ausschließlich einen künstlichen Workspace und eine künstliche Quelle.

| Rohe JSON-Argumente (Ausschnitt) | Vor der Korrektur | Nach der Korrektur |
| --- | --- | --- |
| `{"query":"first","query":"second","limit":1}` | Doppelte Query wurde im Bindepfad zusammengefasst; synthetisches Suchresultat. | Frame verworfen. |
| `{"query":"first","qu\u0065ry":"second","limit":1}` | Äquivalenter Name trotz Escape-Schreibweise. | Frame verworfen. |
| `{"query":"alpha","limit":51,"limit":1}` | Der gültige zweite Wert verdeckte den ersten. | Frame verworfen. |

Die Beispiele illustrieren die Namenskonflikte; die exakten Roh-Testdaten stehen im [Child-Process-Test](https://github.com/MaikHo/MaiksB-Studio/blob/5182e95a9f1d7f78e1be47370313436f2234df0e/tests/MaiksB.Studio.Tests/LocalMcpHostTests.cs). Doppelte äußere `name`- und `arguments`-Eigenschaften wurden im ursprünglichen Host bereits durch sichere SDK-Fehler abgefangen. Ein tatsächlicher Zugriff auf eine fremde Quelle wurde nicht beobachtet.

**Prüfgrenze:** Der [begrenzte STDIO-Stream](https://github.com/MaikHo/MaiksB-Studio/blob/5182e95a9f1d7f78e1be47370313436f2234df0e/src/MaiksB.Studio.Mcp/BoundedStdioInputStream.cs) prüft zuerst striktes UTF-8 und das vollständige LF-terminierte Frame, bevor Bytes an die SDK-Bindung gelangen. Mit .NET 10 lässt sich `JsonDocumentOptions.AllowDuplicateProperties = false` setzen. Schlägt das Parsen fehl, unterscheidet ein zweiter Parse mit identischen Syntax- und Tiefenregeln (Duplikate erlaubt) syntaktisch ungültige Daten von gültigem, aber mehrdeutigem JSON. Ersteres bleibt dem bisherigen SDK-Fehlerpfad überlassen; Letzteres beendet diesen begrenzten Forschungs-Host sicher (Exitcode 1, keine Suchantwort, keine Eingabedetails in stderr). Gleiche Eigenschaftsnamen in verschiedenen Objekten bleiben zulässig. Die Festlegung, den Prozess bei mehrdeutigem Frame zu beenden, ist eine Hostentscheidung und keine Vorschrift für alle MCP-Transporte.

**Nachweis und Grenzen:** [Technischer Projektbefund](https://github.com/MaikHo/MaiksB-Studio/blob/5182e95a9f1d7f78e1be47370313436f2234df0e/docs/issue-115-mcp-json-eindeutigkeit.md), 61 gezielte kombinierte MCP-/Lernpfad-Tests am Integrationsstand sowie [PR-CI](https://github.com/MaikHo/MaiksB-Studio/actions/runs/51754385558) und [Main-CI](https://github.com/MaikHo/MaiksB-Studio/actions/runs/51756092596) jeweils 5/5 erfolgreich. Dies ist ein übernommener Projektnachweis, kein neuer Modell- oder KB-Laborlauf. Keine produktive Clientautorisierung, keine neue Grant-Freigabe, keine Aussage über andere SDKs. Für eigene Adapter die Eindeutigkeit vor der Dictionary-Bindung testen; anschließend weiterhin Argumenttypen, Grenzen und fachliche Autorisierung unabhängig durchsetzen. Ergänzend: [Tool Calling mit kleinen Modellen](../agentic/tool-calling-kleine-modelle.md) zur allgemeinen JSON- und Argumentvalidierung.

## Versionsgrenze: `structuredContent` muss nicht mehr ein Objekt sein

**Quellenvergleich (20.12.2026):** In [MCP 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/server/tools#structured-content) ist `structuredContent` ein JSON-Objekt. [MCP 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#structured-content) erlaubt auch Arrays, Strings, Zahlen, Booleans und `null`, sofern der Wert zum veröffentlichten `outputSchema` passt. Das betrifft den ganzen Ergebniswert, nicht nur optionale Felder in einem Objekt wie im SDK-Versuch oben.

Für einen Client sind drei Prüfungen getrennt:

1. **Antworttyp und Ausführungszustand.** Laut [Schema 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/schema) ist `resultType: "complete"` ein vollständiges Toolresultat, kein fachlicher Erfolg. Auch solche Antworten können `isError: true` enthalten. Ein fehlender `resultType` wird bei älteren Servern als `complete` behandelt; das macht die Antwort nicht zu einer Antwort der neueren Protokollversion.
2. **Anwesenheit und Wert.** Bei einem Schema `{"type":"boolean"}` darf `structuredContent: false` ein gültiger Nutzwert sein, wenn kein Toolfehler vorliegt. Bei einem Schema, das `null` zulässt, ist explizites `null` nicht dasselbe wie ein fehlender Schlüssel. Über der JSON-Antwort deshalb beispielsweise in C# `TryGetProperty` und in Python `"structuredContent" in result` verwenden, bevor der Wert validiert wird. Eine Wahrheitsprüfung oder `get` ohne eigenen Marker verwischt diese Unterschiede.
3. **Kompatibilitätstext und Abnahmeregel.** Beide Revisionen empfehlen einen zusätzlichen Textblock für ältere Clients. Ein Host, der strukturiertes Output erwartet, sollte fehlende oder schemawidrige Werte als Vertragsabweichung melden, statt Text ungeprüft zum bestätigten Nutzwert zu machen. Das ist eine Host-Empfehlung, keine Behauptung über alle SDKs.

**Prüfumfang:** Quellen und eine kleine synthetische JSON-Gegenprobe zur Feldanwesenheit; kein neuer SDK-, Server-, Netzwerk- oder Modelllauf.

[Zur Übersicht über MCP 2026-07-28](protokoll-2026-07-28.md).

