---
title: "Bruno: API-Anfragen als versionierte Dateien"
kind: guide
updated: 2026-12-10
tags: [api, http, diagnose]
---

# Bruno: API-Anfragen als versionierte Dateien

## Wann es passt

Bruno ist ein aktiver API-Client mit lokal gespeicherten Collections. Damit kannst du eine synthetische Request-Sammlung neben den API-Tests im Repository ablegen, Unterschiede im Diff sehen und dieselbe Collection kontrolliert per CLI ausführen. Der Client erzeugt eigene Requests; wenn du wissen willst, was ein anderer eigener Prozess sendet, ist ein Debugging-Proxy die passende Kategorie.

## Lizenz, Teamarbeit und Geheimnisse

Der veröffentlichte Kern des Projekts steht laut [LICENSE](https://github.com/usebruno/bruno/blob/main/LICENSE) unter MIT. Mehrwertfunktionen und kommerzielle Editionen sind getrennt zu prüfen. Lokale Dateien machen Zusammenarbeit über Git einfach, aber ein Push ist eine eigene Datenweitergabe: erfundene Beispiele, nicht personenbezogene Antworten und Referenzen auf Geheimnisse statt echter Tokens committen. JavaScript in importierten Collections ist ausführbarer Inhalt; vor einem Import und erst recht vor CI-Ausführung prüfen. [Projekt und CLI](https://github.com/usebruno/bruno), [Anbieterpläne](https://www.usebruno.com/pricing).

Zu [Installation](installation.md), [Bedienung](benutzung.md) und [Werkzeugvergleich](../einstieg.md). Quellen gesichtet am 10.12.2026; keine Editions- oder Paketinstallation behauptet.
