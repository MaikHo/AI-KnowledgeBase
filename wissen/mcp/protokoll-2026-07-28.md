---
title: "MCP 2026-07-28: Protokollzustand und Anwendungszustand trennen"
kind: guide
updated: 2026-12-06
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

## Quellen

- [MCP: Release-Ankündigung 2026-07-28](https://blog.modelcontextprotocol.io/posts/2026-07-28/)
- [MCP: Spezifikation 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28)
