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

## Community-Vorlagen: Kopieren ist weder Aktivieren noch Aktualisieren

Im [öffentlichen Community-Feed](https://community.relationflow.io/home) finden sich unter anderem geteilte Agenten, Skills, Prompts und Workflows. Die Vorlage [„Handwerk · Terminerinnerungen & Tagesübersicht“](https://community.relationflow.io/workflows/handwerk-terminerinnerungen-tagesuebersicht-b259a53745a44a378bcefe0e5005c88e) zeigt Zeitplan, Vorbereitung, Vollständigkeitsprüfung und Freigabe. Nur der freigegebene Zweig sieht den Versand vor; bei Ablehnung endet der Ablauf. Laut Anbieter erstellt die Übernahme eine Kopie im eigenen Workspace, die erst nach Einrichtung und Aktivierung startet. Der öffentliche Stand ist ein Snapshot vom 30.11.2026. Bereits importierte Kopien werden bei Änderungen am Original nicht automatisch aktualisiert. Quellenprüfung am 12.12.2026; nichts importiert oder ausgeführt.

**Für einen eigenen Vorlagenkatalog:** Herkunft und Vorlagenrevision an der Kopie speichern. Verbindungen, Rollen, Empfänger und Zeitplan im eigenen Workspace prüfen, bevor jemand die Kopie aktiviert. Ein späteres Update als sichtbaren Vergleich anbieten, nicht als stillen Austausch einer bereits freigegebenen Fassung. Der Community-Eintrag belegt einen Import innerhalb von RelationFlow, aber weder einen offenen Exportstandard noch Ausführbarkeit in einer anderen Umgebung.
