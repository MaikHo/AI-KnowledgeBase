---
title: "T3 Code: Eine Oberfläche für mehrere Coding-Agenten"
kind: guide
updated: 2026-12-12
tags: [agentic, coding-agents, codex, claude-code, opencode, privacy]
description: "Was T3 Code beim Arbeiten über Desktop, Web und Handy übernimmt, wo Agenten laufen und welche Datenwege zu prüfen sind."
---

# T3 Code: Eine Oberfläche für mehrere Coding-Agenten

T3 Code bedient Coding-Agenten, die auf einem Rechner oder Server installiert sind. Du kannst einen Auftrag am Desktop geben und später die Threads am Handy ansehen. Die eigentliche Arbeit findet auf dem erreichbaren Host statt, nicht auf dem Telefon. [Release v0.1.16 vom 12.12.2026](https://github.com/pingdotgg/t3code/releases/tag/v0.1.16) · [README am Release-Commit](https://github.com/pingdotgg/t3code/blob/64fe9a63cd58b36bf61ef950796c1a2f7fcfcbff/README.md)

## Was beim parallelen Arbeiten hilft

Die [Thread-Dokumentation](https://github.com/pingdotgg/t3code/blob/64fe9a63cd58b36bf61ef950796c1a2f7fcfcbff/docs/user/thread-sidebar.md) beschreibt eine **Working**-Rubrik im Betastatus. Unangepinnte Threads verschwinden während der Arbeit aus dem aktiven Stapel und kommen nach Abschluss, Fehler oder notwendiger Eingabe nach oben. Gruppierte Threads sind eine Ausnahme. In der alternativ projektweise gruppierten Seitenleiste ist Working abgeschaltet. Das macht Rückfragen sichtbar, belegt aber keine eigenständig entscheidende Projektleitung.

Für unabhängige Änderungen kann T3 Code einen eigenen Git-Worktree mit Branch und Arbeitsverzeichnis anlegen. Mehrere Threads im selben Checkout teilen dessen Branch. Ein Worktree verhindert nicht von selbst, dass ein Programm auf andere Dateien, Dienste oder Zugangsdaten zugreift; Host- und Providerrechte bleiben eine getrennte Frage.

## Wo das System tatsächlich arbeitet

| Ebene | Aufgabe | Was prüfen? |
| --- | --- | --- |
| Desktop, Web, Smartphone | Projekt wählen, Threads verfolgen und Antworten bzw. Freigaben geben. | Welcher Client ist wirklich mit welchem Host verbunden? |
| T3-Host | Verwaltet Threads, Arbeitskopien und die Anbindung der Agenten auf dem Rechner. | Was passiert, wenn das letzte Desktopfenster geschlossen wird? Für einen dauerhaft laufenden Host nennt die Doku einen separaten Hintergrunddienst. |
| Coding-Agent und Modell | Der Anbieter-Client führt die Coding-Sitzung aus; das konfigurierte Modell beantwortet die Anfragen. | Ein lokaler Agentenprozess belegt nicht, dass Modellanfragen lokal bleiben. Modellroute, Tools und Freigaben separat betrachten. |

Die [Fernzugriffs-Doku am Release-Stand](https://github.com/pingdotgg/t3code/blob/64fe9a63cd58b36bf61ef950796c1a2f7fcfcbff/docs/user/remote-access.md) unterscheidet T3 Connect, direktes Pairing in einem privaten Netz und Desktop-Zugriff über SSH. Ein automatisch entdeckter Netzpfad, dessen Anmeldung noch über T3 Connect läuft, bleibt davon abhängig, bis er separat direkt gepaart ist. Die [Produktdokumentation](https://t3.codes/docs) bezeichnet lokale Modelle nicht als Schwerpunkt und nennt OpenAI-kompatible lokale Endpunkte etwa für leichte Textaufgaben wie Threadtitel. Das belegt kein vollständiges lokales Ollama-Coding-Setup.

## Fernbedienung und Rechnerwechsel sind zwei verschiedene Dinge

[Antonio Agudos Kurzguide, S. 1–3](https://antonioagudo.com/downloads/2026-12-t3-code-guide.pdf) ergänzt die Bedienperspektive. Der Abgleich mit der [Originaldokumentation zu v0.1.16](https://github.com/pingdotgg/t3code/blob/64fe9a63cd58b36bf61ef950796c1a2f7fcfcbff/docs/user/remote-access.md#continue-a-thread-on-another-machine) zeigt:

- **Nur die Oberfläche wechseln:** Der Agent bleibt auf seinem bisherigen Host.
- **Thread übergeben:** Bei verknüpften Rechnern kann ein ruhender Thread Gesprächsausschnitt und Git-Arbeitsstand übergeben, einschließlich ungepushter Commits, Änderungen und neuer Dateien. Das Ziel arbeitet in einem neuen Worktree weiter; die Quellkopie bleibt schreibgeschützt. Laufende Prozesse werden nicht verschoben; lange Verläufe können gekürzt ankommen. Ignorierte Dateien wie `.env` bleiben zurück. Geplante Tasks, die Nachrichten an diesen Thread senden, bleiben auf der Quelle und schalten sich beim nächsten Lauf ab; am Ziel müssen sie neu eingerichtet werden.
- **Ausführung isolieren:** [Docker dokumentiert eine SSH-Anbindung](https://docs.docker.com/ai/sandboxes/integrations/t3-code/): Aus Sicht von T3 ist die Sandbox ein SSH-Host, keine eigene T3-Isolationsfunktion. Zugängliche Arbeitsdateien, Credentials und Netzwerkziele bleiben Teil der eigenen Freigabe. Die Empfehlung zu breitem Zugriff im Guide ist deshalb kein Sicherheitsaudit und hier keine Empfehlung.

Für einen eigenen Agent Host folgt daraus: Bei einer Rechnerübergabe explizit dokumentieren, was verlagert wird, welche Aufgaben neu verbunden werden müssen und was am Ziel noch nicht geprüft ist. Ein dokumentierter Handoff ist kein Nachweis für Crash-Recovery. Nicht praktisch getestet.

## Datenschutz: Was sich mit v0.1.12 geändert hat

Die Änderung [PR #42299](https://github.com/pingdotgg/t3code/pull/42299) ist im [Quellstand v0.1.12](https://github.com/pingdotgg/t3code/blob/v0.1.12/apps/server/src/telemetry/Identify.ts#L131-L165) sichtbar. Zur Installationsidentität dient dort ein Hash einer lokalen Zufalls-ID, nicht die Codex- oder Claude-Account-ID aus den Anmeldedateien. Der [Quellstand v0.1.16](https://github.com/pingdotgg/t3code/blob/64fe9a63cd58b36bf61ef950796c1a2f7fcfcbff/apps/server/src/telemetry/Identify.ts#L131-L165) behält diese Unterscheidung bei. Das ist ein Befund zu diesem Teil der Telemetrie, keine Aussage „T3 sendet keine Daten“.

Laut [Telemetrie-Doku v0.1.16](https://github.com/pingdotgg/t3code/blob/64fe9a63cd58b36bf61ef950796c1a2f7fcfcbff/docs/user/telemetry.md) sind Nutzungsereignisse, T3-Connect-Diagnostik und selbst konfigurierte OpenTelemetry-Ziele getrennte Pfade. Dokumentiert sind unter anderem eine gehashte T3-Connect-Kennung bei angemeldetem Konto und Gerätekennungen; Anbieter-Credentials und T3-Connect-Identität sind verschiedene Dinge. Zusätzlich bleiben die Datenflüsse der Coding-Agenten, Modellanbieter und Werkzeuge zu prüfen. Den angebotenen Schalter nicht mit einem Nachweis „kein Netzwerkverkehr“ verwechseln.

## Was sich davon übernehmen lässt

Für eine eigene Oberfläche würde ich mit **Arbeitet**, **Braucht Entscheidung** und **Ergebnis liegt vor** anfangen. Der Arbeitsstatus gehört zum Auftrag und bleibt erhalten, wenn der Client geschlossen wird. Nur die Oberfläche zu wechseln genügt nicht für organisationsweite Berechtigungen, Wissensverwaltung, fachliche Freigaben oder Wiederanlaufregeln. Den Ansatz mit einem harmlosen Testrepo prüfen: einen Lauf starten, den Client wechseln, eine Freigabe offenlassen und prüfen, ob sie eindeutig beim richtigen Auftrag ankommt. Danach Netzroute, Sitzungswiderruf und Neustart separat nachweisen.

**Lizenz:** [MIT für den Repository-Quellcode](https://github.com/pingdotgg/t3code/blob/64fe9a63cd58b36bf61ef950796c1a2f7fcfcbff/LICENSE); [Marken, Name und Logos](https://github.com/pingdotgg/t3code/blob/64fe9a63cd58b36bf61ef950796c1a2f7fcfcbff/README.md#trademarks-and-forks) sind laut Projektbeschreibung davon getrennt. Komponenten eines eigenen Builds separat prüfen. **Nachweisgrenze:** Release, Doku und Telemetrie-Code am 12.12.2026 geprüft. Keine App installiert, kein Konto verbunden, kein Netz-, Modell- oder Praxislauf.
