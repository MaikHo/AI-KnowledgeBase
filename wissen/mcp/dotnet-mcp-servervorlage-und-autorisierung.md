---
title: "Die .NET-MCP-Servervorlage richtig absichern"
kind: guide
updated: 2026-12-12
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

## Mandantenrechte: Das Tool-Argument ist keine Identität

**Quellenstand: 12.12.2026.** Eine vom Modell übergebene Seriennummer ist die Kennung einer angefragten Anlage, keine Berechtigung und keine Mandantenzuordnung. Der HTTP-MCP-Server nimmt die Identität aus der validierten Anfrage. Den zulässigen Mandantenkontext leitet er aus vertrauenswürdigen Claims oder einer serverseitig geprüften Mitgliedschaft ab. Ein Benutzer kann mehrere Mitgliedschaften haben; ein gewünschter Mandant aus der Oberfläche wäre dann eine Auswahl, die der Server erst gegen diese Mitgliedschaften prüft. Tool-Recht und Recht auf die konkrete Anlage sind zwei Prüfungen. Siehe [ressourcenbasierte Autorisierung in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resource-based?view=aspnetcore-10.0).

**Für Freigabe und Tests:** Zugriff auf eine erlaubte Anlage muss funktionieren; unbekannte und fremde Anlagen sollen für den Aufrufer bei Bedarf gleich aussehen und keine geschützten Daten zurückgeben. Gleicher Fehlertext allein reicht nicht: auch Status bzw. MCP-Fehlerobjekt und Antwortinhalt prüfen. Intern kann ein geschütztes Auditprotokoll Gründe unterscheiden. Ein Token mit falscher Audience wird abgelehnt; das eingehende MCP-Token nicht als pauschale Berechtigung an eine andere API weitergeben. Der nachgelagerte Dienst braucht eigene, für ihn ausgestellte und angemessen beschränkte Zugangsdaten. Siehe [MCP Security Best Practices](https://modelcontextprotocol.io/docs/2026-07-28/tutorials/security/security_best_practices#token-passthrough).

Anstoß: [Florian Baders LinkedIn-Beitrag](https://lnkd.in/p/ejcsku5D), dessen Vorschau das Anlagenbeispiel beschreibt. Belegt sind hier die referenzierten Sicherheitsprinzipien, nicht die Implementierung des dort genannten Serviceportals. Keine eigenen Interoperabilitäts- oder Laufzeittests.

Ein [Praxisbeispiel für die Trennung von Entwurf und Aktivierung](relationflow-entwurf-und-aktivierung.md) veranschaulicht, warum der Transport selbst keine fachliche Freigabe belegt.
