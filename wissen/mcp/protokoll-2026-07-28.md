---
title: "MCP 2026-07-28: Protokollzustand und Anwendungszustand trennen"
kind: guide
updated: 2026-12-10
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
