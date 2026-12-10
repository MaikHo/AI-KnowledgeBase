---
title: "Postman installieren und aktualisieren"
kind: guide
updated: 2026-12-10
tags: [api, http, diagnose]
---

# Postman installieren und aktualisieren

## Plattformen laut Hersteller

| System | Dokumentierter Weg | Voraussetzungen und Kontrolle |
| --- | --- | --- |
| Windows | Passenden Installer von der [Downloadseite](https://www.postman.com/downloads/) verwenden. | Windows 10 oder neuer; Architektur x64 bzw. ARM64 passend wählen. |
| macOS | Download nach Applications verschieben oder `brew install --cask postman`. | Laut v12-Dokumentation ab 12.34.2 mindestens macOS 12. Intel und Apple Silicon unterscheiden. |
| Ubuntu | Bei vorhandenem Snap: `sudo snap install postman`. Der Hersteller bietet alternativ ein Archiv an. | Ubuntu 22.04 oder neuer laut Systemanforderungen; bei fehlender Bibliothek `sudo apt install libx11-xcb1`. Anwendung nicht als root starten. |
| Arch Linux | Nicht in der offiziellen Supportliste der Desktop-App. | Keine AUR-Installation als offiziellen Weg ausgeben. Bei Bedarf separat Paketquelle, Maintainer und Architektur prüfen. |

## Aktualisieren und prüfen

Beim Snap denselben Verteiler verwenden: `sudo snap refresh postman`. Beim Homebrew-Cask `brew upgrade --cask postman`. Bei manueller Installation dem Updater der App bzw. dem Originaldownload folgen, keinen zweiten Paketweg darüberlegen. Die installierte Version vor einer Diagnose notieren und zuerst einen lokalen GET gegen das Labor ausführen. Proxy- und Zertifikatseinstellungen beim Versionswechsel nicht blind kopieren.

Stand 10.12.2026; diese Wege sind dokumentiert, nicht in der GUI nachgestellt. [Postman: Installation](https://learning.postman.com/docs/getting-started/installation/install-app/), [Systemanforderungen](https://learning.postman.com/docs/getting-started/installation/system-requirements/). Weiter mit [Bedienung](benutzung.md).
