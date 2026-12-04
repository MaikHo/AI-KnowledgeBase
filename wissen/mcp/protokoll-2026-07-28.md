---
title: "MCP 2026-07-28: Protokollzustand und Anwendungszustand trennen"
kind: guide
updated: 2026-12-04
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

Die [Versionierungsregeln für 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning) lassen den Client die Revision pro Anfrage deklarieren; der bisherige Initialisierungshandshake und die frühere Session-ID entfallen. Die [C#-SDK-Seite zum Transportmodus](https://csharp.sdk.modelcontextprotocol.io/v2/concepts/stateless/stateless.html) beschreibt dagegen eine Betriebsoption für einen Transport, der Sessions grundsätzlich kennt. SDK-Namensraum oder Modusname allein belegen keine Protokollkompatibilität. Bei älteren Implementierungen den für sie dokumentierten Lifecycle prüfen, bei 2026-07-28 einen unterstützten und einen explizit nicht unterstützten Versionswert testen.

[Handbuch, Kap. 6.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md) · [Quellenreview](../agentic/handbuch-quellenreview.md#stichprobe-1-mcp-quellen-passen-nicht-auf-dieselbe-protokollgeneration)

## Quellen

- [MCP: Release-Ankündigung 2026-07-28](https://blog.modelcontextprotocol.io/posts/2026-07-28/)
- [MCP: Spezifikation 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28)
