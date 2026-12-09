---
title: "OpenCode Browse: Browserzugriff als eigene Freigabegrenze"
kind: guide
updated: 2026-12-09
tags: [opencode, mcp, browser, governance]
---

# OpenCode Browse: Browserzugriff als eigene Freigabegrenze

**Browse ist kein isolierter Testbrowser per Definition.** [Browse v0.3.1](https://github.com/anomalyco/browse/releases/tag/v0.3.1) verbindet einen MCP-Server mit einer Browser-Erweiterung. Laut Anbieter können Agenten damit Tabs bedienen und vorhandene Anmeldungen im verwendeten Profil nutzen. Das ist ein anderer Zweck als das [eingebaute Desktop-Browser-Namespace](https://opencode.ai/docs/tools/#browser) von OpenCode. Datenquellen, Aufrufrechte und Ausgabegrenzen daher je Verbindung dokumentieren.

## Wann ich es einsetzen würde

Für reproduzierbare UI-Prüfung einer eigenen Demo eher einen **separaten Testbrowser ohne persönliche Logins und ohne private Erweiterungen** verwenden. Der Handoff ist sinnvoll, wenn der Mensch einen eigenen Schritt übernehmen soll; er ist keine pauschale Freigabe für Folgeaktionen. Eine URL-Allowlist ist eine zusätzliche Einschränkung, keine Garantie für Datenminimierung, Schutz vor Instruktionen aus Webseiten oder Kontrolle über nachgelagerte Modellanbieter. Eine lokale Erweiterung zählt nicht als Beleg, dass Tool-Ergebnisse lokal bleiben.

- **Lesen und Aktion getrennt freigeben.** Screenshot für einen UI-Test ≠ Formular absenden oder etwas in einem angemeldeten Konto ändern.
- **Aufnahmen wie sensible Daten behandeln.** Screenshot, Tab-Aufnahme und Netzwerkaufzeichnung können im Browser sichtbare Inhalte oder Anfragedaten enthalten. Nur explizit benötigte Artefakte zulassen, vor Übertragung prüfen und aufräumen.
- **Installation bewusst begrenzen.** Das [Release-README](https://github.com/anomalyco/browse/blob/v0.3.1/README.md) beschreibt, dass der Installer Konfigurationen erkannter MCP-Clients ändern kann. Einzelnen Client und Profil bewusst wählen statt eine globale Aktivierung einzuführen.

**Prüfvorschlag, nicht ausgeführt:** Lokale synthetische Testseite, keine Konten. Erst Lesen und Screenshot passend zur Aufgabe, dann mit getrenntem Stub nachweisen, dass nicht genehmigte Schreibaktionen unterbleiben. Sichtbaren Tabzustand, abgegebene MCP-Daten und eventuelle Modellweitergabe getrennt protokollieren. Kein Browserprofil verbunden und keine Erweiterung installiert.

## Quellen

- [OpenCode Browse](https://opencode.ai/de/product/browse) · [Browse v0.3.1: Quell- und Installationsdokumentation](https://github.com/anomalyco/browse/blob/v0.3.1/README.md) · [OpenCode Tools](https://opencode.ai/docs/tools/). Geprüft am 09.12.2026.
