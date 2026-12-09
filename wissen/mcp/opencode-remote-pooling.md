---
title: "OpenCode 2.5.0: Remote-MCP-Verbindungen können Arbeitsordner übergreifen"
kind: guide
updated: 2026-12-09
tags: [mcp, opencode, pooling, governance]
description: "Warum eine unveränderte MCP-Konfiguration nach einem Update ein anderes Verbindungsverhalten haben kann."
---

# OpenCode 2.5.0: Remote-MCP-Verbindungen können Arbeitsordner übergreifen

Beim Wechsel auf OpenCode 2.5.0 kann dieselbe Remote-MCP-Konfiguration mehrere Arbeitsordner über eine gemeinsame Verbindung bedienen. Damit sinkt die Zahl der Verbindungen. Wenn ein Server fachlichen Zustand an eine Verbindung bindet, ist aber zu prüfen, ob dieser Zustand noch zum richtigen Arbeitsordner gehört.

## Was sich laut Upstream ändert

- OpenCode 2.5.0 bündelt kompatible Remote-Server, die das MCP-Protokoll **2026-07-28** verwenden, über Arbeitsordner mit gleicher Konfiguration. Zuvor war dieses Pooling für Remote-Server standardmäßig aus.
- `pool: false` am konkreten Remote-Server stellt die getrennte Verbindung pro Arbeitsordner wieder her. Lokale Server bleiben laut Änderung standardmäßig ungepoolt; die Aussage gilt nicht pauschal für ältere oder nicht kompatible Remote-Server.
- Die alte Konfiguration kann weiterhin gültig sein, obwohl sich ihr Verhalten ändert. Eine bestandene Schema-Validierung genügt daher nicht als Upgrade-Test.

Primärbelege: [Release v2.5.0](https://github.com/anomalyco/opencode/releases/tag/v2.5.0) und [Änderung #68977 mit dokumentierter Kompatibilitätsmatrix](https://github.com/anomalyco/opencode/pull/68977), geprüft am 09.12.2026. Nur Release und Änderungsdokumentation geprüft; kein eigener OpenCode- oder MCP-Lauf.

## Was ein Betreiber prüfen sollte

Nutze für eine spätere Abnahme zwei synthetische Arbeitsordner mit absichtlich verschiedenen Beispieldaten. Prüfe bei gleicher Konfiguration erst die fachliche Zuordnung von Antworten und Abonnements; beobachte getrennt, wie viele Serververbindungen entstehen. Wiederhole mit `pool: false`. Die benötigte Isolation muss der Dienst bei jedem Aufruf anhand von Identität, Projekt und Berechtigung durchsetzen. Getrennte Verbindungen allein sind keine Autorisierungsregel.

Wer einen laufenden Praxistest vergleichbar halten will, ändert die Testversion nicht nebenbei. Prüfe das neue Verhalten separat, bevor du den Sollstand änderst. Grundlagen: [MCP-Protokollverhandlung und Transporte](protokollverhandlung-und-transporte.md).
