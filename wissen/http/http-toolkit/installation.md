---
title: "HTTP Toolkit installieren und sauber zurücknehmen"
kind: guide
updated: 2026-12-10
tags: [api, http, diagnose]
---

# HTTP Toolkit installieren und sauber zurücknehmen

## Unterstützte Wege

| System | Dokumentierter Einstieg | Aktualisieren |
| --- | --- | --- |
| Windows | Hersteller-Installer oder `winget install httptoolkit`; alternativ die portable ZIP. | Gleichen Weg verwenden, z. B. `winget upgrade httptoolkit` bei WinGet. Keine Firewall-Freigabe fürs Netz nötig, um einen Loopback-Test zu fahren. |
| macOS | Hersteller-DMG öffnen und Anwendung nach Applications ziehen; Homebrew ist als Alternative dokumentiert. | Mit dem ursprünglichen Paketweg aktualisieren. Signatur-/Systemprüfungen nicht abschalten. |
| Ubuntu | Passendes Hersteller-DEB laden; `sudo apt install ./DATEI.deb` aus dem Downloadordner, DATEI ersetzen. | Passendes neues Originalpaket verwenden, wenn kein verwalteter Updateweg eingerichtet ist. |
| Arch Linux | Upstream verweist auf das AUR: `yay -S httptoolkit`. | AUR-Quellen und PKGBUILD vor Updates prüfen; kein offizielles Arch-Repo-Paket behaupten. |

## Rücknahme prüfen

Erst das abgegriffene Testprogramm und das dedizierte Terminal/Profil schließen, dann den Debugger beenden. Manuell geänderte Proxywerte oder Trust-Einstellungen im genau betroffenen Testprofil zurücksetzen; keine anderen Organisationszertifikate entfernen. Bei einem isolierten Docker-Versuch nur die Testcontainer entfernen und sicherstellen, dass der normale Docker-Kontext unverändert ist. Danach die ursprüngliche Verbindung mit einer neuen direkten Anfrage prüfen und Mitschnitte nach Bedarf löschen.

Stand 10.12.2026; Installationswege dokumentiert, nicht ausgeführt. [Installer-Doku](https://httptoolkit.com/docs/getting-started/installing/), [Windows-WinGet](https://httptoolkit.com/download/win-winget/), [Docker-Leitfaden](https://httptoolkit.com/docs/guides/docker/). Weiter mit [Bedienung](benutzung.md).
