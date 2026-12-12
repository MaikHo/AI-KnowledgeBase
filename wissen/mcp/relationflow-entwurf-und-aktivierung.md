---
title: "RelationFlow und MCP: Einen Ablauf entwerfen heißt nicht, ihn zu aktivieren"
kind: guide
updated: 2026-12-12
tags: [mcp, workflow, automation, approvals]
description: "Eine Anbieter-Demo als Ausgangspunkt für getrennte Entwurfs-, Freigabe- und Ausführungsrechte."
---

# RelationFlow und MCP: Einen Ablauf entwerfen heißt nicht, ihn zu aktivieren

Das [RelationFlow-Team beschreibt am 04.12.2026](https://community.relationflow.io/discussions/geplant-94125c3a-dbe2-40fc-94e6-9479a41353ac) drei Beispiele für seinen MCP-Zugang aus Claude: einen Angebotsassistenten, einen Workflow-Entwurf für die Vertriebsplanung und einen Skill für Mailantworten. Änderungen sollen laut Anbieter eine Freigabe in RelationFlow voraussetzen. Das ist eine öffentliche Anbieterbeschreibung, **keine unabhängige Prüfung der Durchsetzung**, der API, der Berechtigungen oder des Datenflusses. Aus dem Beitrag folgt auch kein Nachweis für Offline-Betrieb.

## Was ein eigener Ablauf trennen sollte

| Schritt | Was geprüft werden soll |
| --- | --- |
| **Entwurf speichern** | Zweck, Schritte und benötigte Rechte sichtbar machen. Noch keinen Zeitplan aktivieren, keine echten Daten senden und keine Fachobjekte extern verändern. |
| **Konkrete Fassung freigeben** | Identität, Rolle, Revision, Datenquellen, erwartete Wirkung und Ziel festhalten. Wird nach der Freigabe etwa der Empfänger geändert, muss die geänderte Fassung erneut geprüft werden. |
| **Ausführen** | Die Fachanwendung prüft die passenden Rechte und den Zustand erneut; Aktivierung eines Workflows ist kein Blankoscheck für seine späteren Wirkungen. |

**Abnahmevorschlag:** Mit einer synthetischen Anfrage einen Angebotsentwurf erzeugen. Danach die Aktivierung ablehnen und nachweisen, dass kein aktiver Zeitplan und keine Nachricht entstanden sind. In einer zweiten Probe eine freigegebene Fassung ändern und nachweisen, dass die alte Freigabe nicht für die neue Fassung gilt. Das sind Prüffälle für einen eigenen Ablauf, keine Aussagen über die RelationFlow-Implementierung.

[MCP-Tool-Annotations](https://blog.modelcontextprotocol.io/posts/2026-03-16-tool-annotations/) sind Beschreibungen, keine Garantie über das wirkliche Verhalten. Der MCP-Transport verbindet die Komponenten; er ersetzt kein Freigabe- oder Rechtegate. Siehe auch [.NET-MCP-Server und Autorisierung](dotnet-mcp-servervorlage-und-autorisierung.md) und [einmalige Freigaben](../agentic/freigaben-einmalig-dotnet.md). Quellen geprüft am 12.12.2026. Kein Connector eingerichtet und kein Workflow gestartet.
