---
title: "Die .NET-MCP-Servervorlage richtig absichern"
kind: guide
updated: 2026-12-09
tags: [mcp, dotnet, security, authorization]
description: "Die Servervorlage erleichtert das Anlegen eines MCP-Projekts, ersetzt aber keine Endpunkt- und Fachrechteprüfung."
---

# Die .NET-MCP-Servervorlage richtig absichern

## .NET 11: Eine Servervorlage ist keine Zugriffskontrolle

**Quellenstand: 09.12.2026.** [Microsofts .NET-11-Ankündigung vom 10.11.2026](https://devblogs.microsoft.com/dotnet/announcing-dotnet-11/) bestätigt, dass das SDK die Vorlage `mcpserver` bündelt. `dotnet new mcpserver -o MyMcpServer` benötigt damit kein separat installiertes Template-Paket. Das erzeugte Projekt nutzt weiterhin das MCP-C#-SDK. Der [ältere Quickstart](https://learn.microsoft.com/dotnet/ai/quickstarts/build-mcp-server) beschreibt den separaten Installationsweg mit `Microsoft.McpServer.ProjectTemplates`; beide Anleitungen beziehen sich auf unterschiedliche Ausgangslagen. Die Bündelung allein ist kein Grund, eine .NET-10-LTS-Anwendung für einen MCP-Adapter zu migrieren.

| Ebene | Aufgabe | Was sie nicht ersetzt |
|---|---|---|
| SDK-Vorlage | Projekt und Beispiel-Tool erzeugen; per `[McpServerTool]` registrierte Methoden können vorhandene Anwendungsdienste aufrufen. | Auswahl, Eingabeprüfung und fachliche Wirkung des Tools. |
| Streamable HTTP | `MapMcp().RequireAuthorization()` bindet eine ASP.NET-Core-Policy an den MCP-Endpunkt. Ein JWT-Bearer-Handler passt zu JWT Access Tokens; der Server prüft insbesondere, ob das Token für diese Ressource ausgestellt wurde. | OAuth-Discovery und eine Entscheidung pro Tool und Datensatz. |
| OAuth-Discovery | Protected Resource Metadata nennt den zuständigen Autorisierungsserver; der Client holt das Token dort. Die MCP-Spezifikation schreibt keinen Anbieter wie Entra ID vor. | Die Policy des MCP-Servers oder die Rechte im Fachservice. |
| Tool und Daten | Das [C#-SDK dokumentiert Autorisierungsfilter](https://github.com/modelcontextprotocol/csharp-sdk/blob/main/docs/concepts/filters.md) für Tool-Metadaten. Der Anwendungsdienst prüft zusätzlich anhand der authentifizierten Identität, ob die angefragten Daten und die Operation für sie freigegeben sind. | Eine Freigabe allein aus dem vom Modell gelieferten Argument. |

**Einordnung:** Bei einer bestehenden Anwendung kann MCP eine dünne Adapterschicht bleiben: Ein Tool ruft etwa den vorhandenen lesenden Lieferstatus-Dienst auf. Die Fachlogik und Datenberechtigungen bleiben dort; ein gültiges Token allein garantiert noch keinen Zugriff auf die konkrete Bestellung. Belege: [Offizielles ASP.NET-Core-Beispiel für geschütztes MCP](https://github.com/modelcontextprotocol/modelcontextprotocol/blob/main/docs/docs/2026-07-28/tutorials/security/authorization.mdx), [MCP-Autorisierung der Revision 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization). Dieser Nachtrag ist eine Quellenprüfung, kein eigener .NET-11-Build oder OAuth-Interoperabilitätstest. Er ändert nichts an bestehenden STDIO-Proben oder deren Grenzen. [Nachverfolgung](https://github.com/MaikHo/AI-KnowledgeBase/issues/25).

[Zur Übersicht über MCP 2026-07-28](protokoll-2026-07-28.md).
