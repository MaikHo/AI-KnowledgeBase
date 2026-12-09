---
title: "Workload Authorization Grant: Handelt der Agent selbst oder im Auftrag eines Nutzers?"
kind: guide
updated: 2026-12-10
tags: [mcp, oauth, security, authorization, agentic-ai]
description: "Was der WAG-Entwurf für die Identität eines Hintergrundagenten regelt und warum er keine Nutzerdelegation ersetzt."
---

# Workload Authorization Grant: Handelt der Agent selbst oder im Auftrag eines Nutzers?

Ein Agent, der Projekt-Tickets sortiert, braucht nicht zwangsläufig das Konto eines Mitarbeiters. Wenn er dagegen dessen persönliche Daten lesen soll, reicht seine eigene Identität nicht. Diese beiden Fälle auseinanderzuhalten ist der wichtigste Nutzen des Workload Authorization Grant (WAG) für den Architekturentwurf.

## Fakten: Grant und Zugriffstoken sind nicht dasselbe

Der [IETF-Entwurf -02, Abschnitte 3 und 5](https://datatracker.ietf.org/doc/html/draft-carleton-workload-authz-grant-02#section-3) beschreibt einen OAuth-Grant für eine Workload, die unter eigener Identität handelt. Er ist ein individueller Internet-Draft, kein RFC und kein Beleg dafür, dass beliebige Produkte zusammenarbeiten.

1. Der **Workload Identity Provider** der Agentenplattform stellt einen signierten, kurzlebigen JWT-Grant aus, der die Workload identifiziert.
2. Der **Authorization Server** des Zielsystems prüft den Grant gegen einen zuvor registrierten, vertrauenswürdigen Aussteller. Er entscheidet nach eigener Policy, ob und mit welchen Rechten er ein Zugriffstoken ausstellt. Ein zuvor unbekannter Agent kann nach dieser Policy zugelassen werden; das ist keine automatische Freigabe.
3. Der **MCP-Server** erhält das ausgestellte Zugriffstoken, nicht den ursprünglichen Grant. Er prüft das Token für seine Ressource; der Dienst muss weiterhin über Werkzeug, Operation und betroffenen Datensatz entscheiden. Die [MCP-Autorisierung der Revision 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization) ist davon getrennt. MCP-Unterstützung allein belegt keine WAG-Unterstützung des Autorisierungsservers.

[Claude Managed Agents](https://platform.claude.com/docs/en/managed-agents/workload-authorization-grants) dokumentiert einen konkreten Beta-Einsatz auf Anfrage: Der Agent greift unter eigener Identität auf einen entsprechend angebundenen MCP-Server zu. Das ist eine dokumentierte Produktfunktion, keine unabhängige Laufzeitmessung und kein allgemeines MCP-Versprechen.

## Einordnung: Zwei synthetische Fälle

| Auftrag | Autorisierung | Was zusätzlich geprüft werden muss |
| --- | --- | --- |
| Ein Hintergrundagent sortiert neue Tickets in einer ausgewählten Projektwarteschlange. | Eigenständige Identität. Ein dediziertes Zugriffstoken für den Ticketdienst passt, wenn dessen Policy diesen Agenten und Zweck zulässt. | Der Dienst akzeptiert nur die vorgesehenen Warteschlangen und Operationen. Die Schreibfreigabe folgt aus der Fachregel, nicht allein aus dem Token. |
| Ein persönlicher Agent soll die privaten Nachrichten eines Mitarbeiters lesen. | Eine separate Nutzerdelegation ist erforderlich; WAG allein überträgt keine Benutzerrechte. | Der Zugriff bleibt auf dieses Konto und den erlaubten Vorgang beschränkt. Der Auftrag im Chat ersetzt weder die Delegation noch die Prüfung des konkreten Postfachs. |

Die Trennung ergänzt [Kapitel 6.2 des technischen Handbuchs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md): Der Host entscheidet, ob ein Aufruf nach seiner Policy zulässig ist. Der Zielserver setzt seine eigenen Rechte durch. Identität, Delegation und fachliche Freigabe gehören als getrennte Angaben in den Audit-Nachweis. Die [.NET-MCP-Servervorlage und Endpunkt-Autorisierung](dotnet-mcp-servervorlage-und-autorisierung.md) behandelt die Zielseite separat.

## Praxischeck: Was vor einer Integration offen bleibt

Der [Entwurf -02, Abschnitt 9](https://datatracker.ietf.org/doc/html/draft-carleton-workload-authz-grant-02#section-9) lässt unter anderem offen, ob ein bereits akzeptierter Grant innerhalb seiner Gültigkeit zwingend als Wiederholung abgewiesen werden muss. Die kurze Laufzeit allein belegt also keinen Schutz vor Wiederverwendung. Für eine spätere Abnahme die konkrete Policy des Autorisierungsservers erfassen und getrennt prüfen: Zugriff auf die vorgesehene Warteschlange erlaubt, Zugriff auf andere Projekte und persönliche Daten ohne Delegation verweigert, Entscheidung und Identität im Audit nachvollziehbar. Das sind Abnahmefälle, keine ausgeführten Tests. Weder ein Token-Austausch noch eine Produktintegration wurden hier getestet.

## Quellen

- [Carleton et al.: Workload Authorization Grant, individueller Internet-Draft -02](https://datatracker.ietf.org/doc/html/draft-carleton-workload-authz-grant-02)
- [Model Context Protocol 2026-07-28: Authorization](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization)
- [Anthropic: Produktdokumentation der WAG-Beta](https://platform.claude.com/docs/en/managed-agents/workload-authorization-grants)
- [Anthropic: Ankündigung vom 8. Dezember 2026](https://claude.com/resources/articles/workload-authorization-grant)
