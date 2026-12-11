---
title: "OpenBot: Was beim Self-Hosting lokal bleibt"
kind: guide
updated: 2026-12-11
tags: [openbot, ag-ui, self-hosting, agentic, lizenz]
description: "Offenes Anwendungstemplate, separat lizenziertes Gedächtnis und die Grenzen eines lokalen Modellendpunkts."
---

# OpenBot: Was beim Self-Hosting lokal bleibt

**Quellenstand 11.12.2026, OpenBot `40123e06ea6f`. Nur Quellenprüfung, keine Installation.**

OpenBot stellt das Anwendungstemplate unter [MIT](https://github.com/CopilotKit/OpenBot/blob/40123e06ea6f5d5458004004c318b5ed2c1752c8/LICENSE). Für dauerhafte Gespräche, Gedächtnis, Learning und weitere Governance-Funktionen nennt das Projekt **CopilotKit Intelligence** als separat lizenzierten Dienst. Der Dienst kann lokal laufen, aber laut [geprüfter README-Stand](https://github.com/CopilotKit/OpenBot/blob/40123e06ea6f5d5458004004c318b5ed2c1752c8/README.md) benötigt die vorgesehene Kubernetes-Produktion eine Produktionslizenz. Kostenlose persönliche Desktop-Nutzung oder ein Evaluationszugang sind keine Freigabe zur Unternehmensproduktion. Die [Anbieter-Preisseite](https://open.bot/pricing) führt Personal und Business getrennt.

| Ebene | Dokumentiert | Nicht damit nachgewiesen |
| --- | --- | --- |
| Arbeitsoberfläche | AG-UI für externe Agenten; [Routines-Dokumentation](https://github.com/CopilotKit/OpenBot/blob/40123e06ea6f5d5458004004c318b5ed2c1752c8/docs/routines.md) trennt angesetzte Arbeit und proaktive Hinweise. | AG-UI liefert nicht automatisch eine verbindliche Aufgabenakte, eine sichere Zielwirkung oder Wiederaufnahme für beliebige Agenten. |
| Modelle und Tools | [geprüfter README-Stand](https://github.com/CopilotKit/OpenBot/blob/40123e06ea6f5d5458004004c318b5ed2c1752c8/README.md) nennt OpenAI-kompatible Modellendpunkte; das [Konfigurationsbeispiel](https://github.com/CopilotKit/OpenBot/blob/40123e06ea6f5d5458004004c318b5ed2c1752c8/.env.example) trennt Modell- und Intelligence-Zugang. Hosted Connector-Provisioning ist ein eigener Pfad. | Ein tatsächlich mit Ollama funktionierender Agentenablauf; jeder einzelne Connector, Datenfluss und Lizenzumfang. Eine Kataloggröße sagt darüber nichts. |
| Betrieb | Der Anbieter dokumentiert Desktop und Kubernetes sowie lokale Intelligence. | Dauerhafter Offline-Betrieb. Der README-Stand nennt Internetbedarf für Erstdownloads, Anmeldung und lokale Lizenzverlängerung. Ein Online-Modell oder Online-Connector bleibt auch bei lokalem Frontend extern. |

**Praktischer Schluss:** Als Vergleich für eine Oberfläche mit Aufgaben, Freigaben und Routines ansehen. Für einen vollständig eigenständig betreibbaren Agent Host zuerst Zuständigkeiten für Aufgabenstatus, Berechtigungen und Gedächtnis prüfen. Anhand derselben Kriterien den lokalen Modellpfad, Netzwerkbedarf und die Lizenz jeder Komponente prüfen. Keine Installation oder Kaufempfehlung.
