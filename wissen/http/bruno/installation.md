---
title: "Bruno installieren und aktualisieren"
kind: guide
updated: 2026-12-10
tags: [api, http, diagnose]
---

# Bruno installieren und aktualisieren

## Paketwege

| System | Startpunkt | Aktualisierung |
| --- | --- | --- |
| Windows | Offizieller Installer; alternativ `winget install Bruno.Bruno`. Für native Windows-ARM64-Binaries nennt die Doku Bruno v3 als Mindestgeneration. | `winget upgrade Bruno.Bruno` bei WinGet-Installation, sonst Desktop-Update bzw. den richtigen Installer. |
| macOS | Offizieller Download oder `brew install bruno`. | Denselben Weg verwenden, bei Homebrew `brew upgrade bruno`. |
| Ubuntu | Passendes `.deb` von der [Downloadseite](https://www.usebruno.com/downloads), dann `sudo apt install ./DATEI.deb` aus dem Downloadordner; DATEI ersetzen. APT-Repository, Flatpak und Snap sind dokumentierte Alternativen. | Neuere Paketdatei mit gleicher Architektur oder Updates des gewählten Paketmanagers. |
| Arch Linux | `yay -S bruno` ist im Upstream-README genannt. Es bleibt ein AUR-Paket, kein Paket aus dem offiziellen Arch-Repository. | PKGBUILD und Quell-URL vor Installation und bei wesentlichen Änderungen prüfen; den bestehenden AUR-Weg verwenden. |

## CLI unabhängig von der Desktop-App

Die [Bruno-CLI](https://docs.usebruno.com/bru-cli/overview) kann Collections ausführen. Für einen geteilten Lauf nicht stillschweigend die jeweils neueste Version installieren: Version und Node-Voraussetzung aus dem passenden Release festlegen und `bru --version` als Nachweis erfassen. GUI- und CLI-Stand nicht gleichsetzen.

Stand 10.12.2026, dokumentiert, nicht lokal installiert. [Installationsdoku im Upstream](https://github.com/usebruno/bruno-docs/blob/main/v3/get-started/bruno-basics/download.mdx), [Projekt-README](https://github.com/usebruno/bruno#installation). Weiter mit [Bedienung](benutzung.md).
