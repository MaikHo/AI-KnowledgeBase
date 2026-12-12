---
title: "Lumo Code: Lokales Modell, Anmeldung und Sitzungsablage getrennt prüfen"
kind: guide
updated: 2026-12-12
tags: [coding-agents, local-inference, acp, mcp, privacy]
description: "Warum der Ollama-Anschluss von Protons Coding-Agent nicht mit vollständig lokalem Betrieb gleichzusetzen ist."
---

# Lumo Code: Lokales Modell, Anmeldung und Sitzungsablage getrennt prüfen

Proton hat [Lumo Code am 10. Dezember 2026](https://proton.me/blog/lumo-code-api) als quelloffenen Coding-Agenten vorgestellt. Laut Anbieter kann er ein Projekt lesen, Dateien ändern, Befehle und Tests ausführen und Änderungen zur Prüfung anzeigen. Für die Einordnung sind Modellverbindung und die übrigen Datenpfade separat zu betrachten.

| Ebene | Dokumentiert | Nicht damit nachgewiesen |
| --- | --- | --- |
| Modellverbindung | Proton führt Ollama und LM Studio neben der Lumo-API und anderen Providern auf. Der Anbieter beschreibt die lokalen Provider auf demselben Rechner. | Kompatibilität aller Modelle und Funktionen, oder Unterstützung eines entfernten internen Ollama-Hosts in genau der beabsichtigten Konfiguration. |
| Anmeldung | Die [Anmeldehilfe](https://proton.me/support/lumo-code-signing-in-plans-and-api-keys) verlangt nach eigener Aussage auch für andere Provider eine Lumo-Anmeldung. Ausgenommen ist `mock`, ein Offline-Ersatz ohne echtes Modell. | Echter Modellbetrieb ohne Konto oder offline. |
| Editor und Sitzungen | `lumo acp` bindet den Agenten über ACP an geeignete Editoren an. Die [Editor-Dokumentation](https://proton.me/support/use-lumo-code-in-your-editor) sagt, dass angemeldete Sitzungen im Lumo-Konto gespeichert werden. | Ein ausschließlich lokaler Sitzungsverlauf oder ein belastbarer Export/Wiederanlauf für einen separaten Agent Host. Insbesondere vor vertraulichen Tests prüfen, was bei lokalen Modellaufrufen in eine angemeldete Sitzung gelangt. |
| Werkzeuge | [Protons MCP-Dokumentation](https://proton.me/support/lumo-code-mcp) beschreibt eine ausdrückliche Vertrauensentscheidung für projektseitig hinterlegte Server, die Programme starten können. | Prozessisolation und ein auf dem Rechner durchgesetztes Verbot externer Verbindungen. |

**Was sollte man sich merken?** Ein Prompt kann zu einem lokalen Modell gehen, obwohl die Anwendung weiterhin ein Konto und eine externe Sitzungsablage verwendet. Für eine Local-first-Bewertung daher getrennt nachweisen, wohin Modellanfragen, Sitzungen und Werkzeugdaten gehen. Dass der Client laut Anbieter quelloffen ist, beantwortet weder die Lizenz eines konkreten Tags noch die Betriebsweise des veröffentlichten Builds.

**Offen:** Keine Installation, keine Paket-/Lizenzprüfung und kein Laufzeittest. Vor einer Empfehlung: konkrete Version und Lizenz prüfen, mit synthetischem Repository und bekannten Testmarkern Modellziel, Sitzungsspeicherung und Wiederanlauf nachvollziehen. Ohne diesen Nachweis ein Vergleichskandidat, kein Ersatz für einen bereits eingesetzten Agenten. Siehe auch [Coding-Harness: Erinnerung, Nachweis und Freigabe](coding-harness-erinnerung-nachweis-freigabe.md).

**ACP ist kein Speicherort.** Die [ACP-Sitzungsspezifikation](https://agentclientprotocol.com/protocol/session-setup) beschreibt das Laden einer bestehenden Sitzung als Fähigkeit, die ein Agent aushandeln muss. Der [ACP-Tool-Aufrufvertrag](https://agentclientprotocol.com/protocol/tool-calls) beschreibt die Berechtigungsabfrage beim Client. Beides beantwortet nicht, wo ein konkreter Agent Sitzungsdaten speichert oder ob sein Tool-Prozess von anderen lokalen Projekten isoliert ist. Die Angaben zu Lumo-Editor-Sitzungen oben stammen deshalb aus der Produktdokumentation, nicht aus ACP. Quellenprüfung 12.12.2026, keine Client- oder Laufzeitprobe.
