---
title: "OpenCode: MCP-Pooling und Workspace-Grenzen"
kind: guide
updated: 2026-12-09
tags: [mcp, opencode, transport, authorization]
description: "Was OpenCodes Remote-Pool teilt und warum wiederverwendete Verbindungen keine Workspace-Rechte verleihen."
---

# OpenCode: MCP-Pooling und Workspace-Grenzen

## OpenCode: MCP-Pooling ist keine Workspace-Freigabe

**Fakten, geprüft am 09.12.2026:** [OpenCode v2.5.0](https://github.com/anomalyco/opencode/releases/tag/v2.5.0) teilt bei Remote-MCP standardmäßig Verbindung und Tool-Katalog zwischen gleich konfigurierten Verzeichnissen, wenn die Verbindung MCP 2026-07-28 aushandelt. `pool: false` schaltet die Wiederverwendung je Server aus; Legacy-Verbindungen werden nicht geteilt. Bei lokalen Prozessservern ist Pooling dagegen standardmäßig aus. [Versionierte Doku](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/services/site/src/docs/content/mcp-servers.mdx#L363-L389), [Upstream-Testmatrix](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/test/mcp/capability.test.ts#L24-L49).

**Quellcodebefund:** Der Remote-Pool-Schlüssel berücksichtigt URL, Fingerprint der Header, OAuth-Konfiguration, aktive OAuth-Credential-ID, Protokoll und Timeouts. Der Projektpfad selbst ist keine Komponente dieses Schlüssels. Eine geteilte Verbindung hat laut Doku keine Roots. Das bedeutet nicht, dass OpenCode bei Tools bereits fachliche Projektzuständigkeit nachweist: Eine Verbindungsidentität darf nicht allein entscheiden, welche Projektdaten ein konkreter Aufruf erhält. [Pool-Schlüssel](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/src/mcp/pool.ts#L67-L126), [Auswahl der Zugangsdaten](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/src/mcp/index.ts#L977-L1003).

**Konsequenz für einen .NET-Host:** Verbindung nur wiederverwenden, wenn Transportprofil und Sicherheitskontext dazu passen. Effektive Rechte beim einzelnen Aufruf weiterhin anhand von Benutzer, Projekt, Aktion und Ressource prüfen; ein vom Modell geliefertes Projektfeld ist für sich keine Autorisierung. Falls ein Dienst nur einen impliziten Verzeichniszustand unterstützt, ist `pool: false` eine Kompatibilitätsmaßnahme, kein Ersatz für diese Prüfung. Anschluss im Handbuch: [Kap. 6.3, C#-Status-Tool](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/03_C%23-Server.md) und [Kap. 6.6, Berechtigungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/06_Berechtigungen.md).

**Abnahmeentwurf:** Mit einem synthetischen MCP-Server und zwei geöffneten Verzeichnissen je einen erlaubten Statusaufruf durchführen. Bei identischer Konfiguration und moderner Revision muss der Test ein gemeinsames Connection-Setup beobachten; bei `pool: false`, Legacy oder unterschiedlichen Zugangsdaten getrennte Setups. Unabhängig davon muss ein Zugriff auf ein nicht freigegebenes Projekt auch bei wiederverwendeter Verbindung abgewiesen werden. Verbindung und Tool-Ergebnis getrennt beobachten; keine Tokens protokollieren. Upstream-Testfälle gelesen, nicht selbst ausgeführt.

[Zur Übersicht über MCP 2026-07-28](protokoll-2026-07-28.md).
