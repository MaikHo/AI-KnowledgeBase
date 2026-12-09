---
title: "Hex: Lokales Diktat und getrennte Ausgabeschritte"
kind: guide
updated: 2026-12-09
tags: [hex, sprache, lokal]
---

# Hex: Lokales Diktat und getrennte Ausgabeschritte

Hex [v3.7.0](https://github.com/anomalyco/hex/releases/tag/v3.7.0) ist ein lokales Desktop-Diktat für macOS, Windows und Linux (App [MIT](https://github.com/anomalyco/hex/blob/v3.7.0/LICENSE); Modelllizenzen separat). Das [README am Tag](https://github.com/anomalyco/hex/blob/v3.7.0/README.md) beschreibt ein beim ersten Start heruntergeladenes Sprachmodell, lokale Erkennung und Einfügen in die aktive Anwendung. Danach sind Erkennung, Ausgabe und optionale Nachbearbeitung getrennt zu betrachten.

| Station | Was praktisch zählt |
| --- | --- |
| Transkription | Für deutsche Fachsprache, C#-Begriffe und Bezeichner ein mehrsprachiges Modell testen, keine rein englischen Benchmarks übertragen. Negationen und exakte Namen sind eigene Fehlerklassen. |
| Ausgabe | Pro Anwendung wählbare Ersetzungen und optionale OpenCode-Nachbearbeitung sind nützlich. Nur der explizit lokale Modellpfad bleibt bei lokaler Nachbearbeitung lokal; Ziel-App, Skripte und ein Cloud-Anbieter können neue Datenpfade öffnen. Terminal oder Chat sollten keine Aktion aus rein diktiertem Text auslösen. |
| Aufbewahrung | Das README nennt standardmäßig sieben Tage Diktatverlauf und ein separates lokales MCP-Angebot. Aufbewahrung, Zugriff auf Verlauf/Meetingdaten und Modellroute getrennt prüfen; optionales MCP ist keine Voraussetzung fürs Diktat. |

**Mein erster Einsatz:** Tatsächlich privat diktieren, aber zunächst ohne OpenCode-Rewrite und ohne MCP. Derselbe synthetische Text in Editor und Terminal, mit Fachbegriffen, „nicht“ und einem Fensterwechsel. Für ein eigenes Werkzeug: [Brepper als Vergleich](brepper-dictate-lokales-diktat-und-aktionswahl.md), sowie die [Abnahmerubrik für Deutsch](../dotnet/whisper-deutsche-transkription-abnehmen.md). Kein eigener Audio- oder Installationstest.

**Windows-Stand am 09.12.2026:** Die offiziellen Release-Assets/Herstelleranleitung belegen eigene Windows-Installer. Einen offiziellen Hex-Eintrag im Microsoft-WinGet-Katalog konnte ich nicht verifizieren. Der bestehende WinGet-Eintrag **für OpenCode** belegt keinen für Hex.

## Quellen

- [Hex-Produktseite](https://anoma.ly/hex/) · [Release 3.7.0](https://github.com/anomalyco/hex/releases/tag/v3.7.0) · [Projekt-README v3.7.0](https://github.com/anomalyco/hex/blob/v3.7.0/README.md) · [Windows-Dokumentation](https://github.com/anomalyco/hex/blob/dev/docs/windows.md).
