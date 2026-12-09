---
title: "OpenTunnel: Verschlüsselung ist keine Zugriffsfreigabe"
kind: guide
updated: 2026-12-09
tags: [opentunnel, tls, governance]
---

# OpenTunnel: Verschlüsselung ist keine Zugriffsfreigabe

OpenTunnel veröffentlicht einen lokal laufenden Dienst unter einer erreichbaren HTTPS-Adresse. Im beschriebenen Design routet der Relay anhand des TLS-Servernamens und reicht den verschlüsselten Transport zum lokalen Client durch. Die TLS-Entschlüsselung für den Webdienst findet dort statt. Das ist eine **Transportgrenze**, keine Identitäts- oder Berechtigungsprüfung für Besucher. Belegt im [README von v0.7.0](https://github.com/anomalyco/opentunnel/blob/v0.7.0/README.md) und in der [Trust Boundary](https://github.com/anomalyco/opentunnel/blob/v0.7.0/docs/trust-boundary.md); Quellenstand 09.12.2026, [MIT](https://github.com/anomalyco/opentunnel/blob/v0.7.0/LICENSE).

## Was den Einsatz entscheidet

- Die zufällige URL ist kein Login und lässt den Dienst nicht privat. Die Anwendung kann eine Verbindung vom lokalen Tunnelprozess als Loopback sehen; „lokal verbunden“ ist daher kein Nachweis eines lokalen oder berechtigten Benutzers.
- HTTPS schützt den Transport. Daraus folgen weder Anonymität gegenüber dem Relay noch Regeln für Speicherung, Identität, Dienstrechte oder Widerruf in der Anwendung. Auch Selbsthosting ersetzt keine dieser Regeln.
- **Sinnvoll:** eine kurzlebige, bewusst freigegebene synthetische Demo ohne produktive Daten. **Kein Standardweg:** Zugang zu Ollama, Open WebUI, n8n-Editor, Entwicklungsservern, Unternehmensdiensten oder Agent-Hosts. Für rein private Nutzung würde ich die Netzwerkgrenze geschlossen lassen, statt Erreichbarkeit mit Zugriffsschutz zu verwechseln.

**Prüfidee, nicht ausgeführt:** In einer kontrollierten Demo darf ein Gast lediglich die ausdrücklich freigegebene Seite sehen; getrennt prüfen, dass ein unberechtigter Zugriff abgelehnt und die Route nach Ablauf tatsächlich beendet wird. Kein Dienst wurde geöffnet.

## Quellen

- [Produktseite](https://opentunnel.xyz/) · [getaggter Quellstand v0.7.0](https://github.com/anomalyco/opentunnel/tree/v0.7.0) · [Vertrauensgrenze](https://github.com/anomalyco/opentunnel/blob/v0.7.0/docs/trust-boundary.md).
