---
title: "Technische Grundlagen: Was beim Arbeiten mit einem Coding-Agenten passiert"
kind: guide
updated: 2026-12-06
tags: [agentic-ai, coding-agents, orchestration, evaluation, software-engineering]
---

# Technische Grundlagen: Was beim Arbeiten mit einem Coding-Agenten passiert

**Kurzurteil:** Vibe Coding und Agentic Software Engineering unterscheiden sich vor allem durch Abnahme und Verantwortlichkeiten. Sie können dieselbe Runtime nutzen. Der [Lesetext](vibe-coding-agentic-engineering.md) erläutert, wann welcher Arbeitsmodus sinnvoll ist; hier geht es um Werkzeuge, Datenfluss und überprüfbare Grenzen.

## Was steckt hinter dem Chat?

| Baustein | Aufgabe | Was er nicht garantiert |
|---|---|---|
| Modell | Wählt auf Basis des aktuell vorgelegten Kontexts einen nächsten Vorschlag: Text, einen Patch-Entwurf oder einen Tool Call. | Kennt nicht automatisch das gesamte Repository und hat keinen eigenen Beweis für Test- oder CI-Erfolg. |
| Harness / Agent-Runtime | Baut den Modellrequest auf, fügt Projektregeln und Werkzeugbeschreibungen hinzu, führt erlaubte Befehle in der Arbeitsumgebung aus und gibt Ergebnisse ans Modell zurück. | Ein angebotenes Tool ist noch keine Freigabe. Tool-Aufruf, erfolgreiches Ende und fachliches Ergebnis sind unterschiedliche Ereignisse. |
| Workspace und Git | Enthalten Ausführungszustand, Basis-SHA, Arbeitsdateien und Diff. Eine getrennte Arbeitskopie hält Änderungen vom Hauptbranch fern. | Ein Git-Branch ist keine Sandbox. Dateisystem-, Netzwerk- und Geheimniszugriff brauchen eine eigene Grenze. |
| Auftrags-/Statusspeicher, optional Orchestrator | Hält Auftrag, Versuch, Status, Abhängigkeiten und zugehörige Artefakte fest. Steuert bei Bedarf mehrere Worker, Wiederaufnahme und Budgets. | Chatverlauf, Log und Checkpoint beweisen keinen externen Seiteneffekt. Ein Scheduler ist für einen einzelnen kleinen Task nicht nötig. |
| Prüfinstanz | Führt benannte Checks am konkreten Head aus, prüft den Diff und entscheidet anhand der Kriterien über Integration. | Grüne Checks gelten nur für das, was tatsächlich geprüft wurde. Selbstgeschriebene, gleichzeitig geschwächte Tests sind kein unabhängiger Nachweis. |

Die Trennung ist eine Arbeitsarchitektur, keine Zertifizierung. [Anthropics Übersicht](https://www.anthropic.com/research/building-effective-agents) unterscheidet fest vorgegebene Workflows von Agenten, die Zwischenschritte dynamischer wählen. [SWE-agent](https://arxiv.org/abs/2405.15793v3) ist ein konkretes Beispiel für eine Agent-Computer-Schnittstelle. Fähigkeiten und Standardrechte unterscheiden sich zwischen lokalen und Cloud-Runtimes und müssen an der eingesetzten Version geprüft werden.

## Ein echter Lauf als Folge beobachtbarer Übergänge

1. **Auftrag einfrieren.** Ziel und Nichtziele, Basis-Commit, erlaubte Pfade, Testdaten, Tests und Freigabe festhalten. Ein Mensch kann den Auftrag bewusst ändern; ein externer Kommentar, Dokumenttext oder Buildlog ist keine neue Autorisierung.
2. **Kontext zusammenstellen.** Der Harness liefert nur einen Ausschnitt: relevante Projektregeln, Dateiinhalte, Tool-Schemas und jüngste Ergebnisse. Weitere Dateien werden lesend geholt. Zusammenfassungen sparen Kontext, ersetzen aber nicht die versionierte Spezifikation und die Artefakte.
3. **Vorschlag und Ausführung trennen.** Das Modell kann `run_tests` vorschlagen; die Laufzeit prüft Phase, Argumente und Rechte, startet ggf. einen Prozess und erfasst Exitcode, Ausgabe und Abbruch getrennt. Geprüfte Eingaben und eine begrenzte Tool-Auswahl helfen; sie ersetzen keine Host-Policy. [16-Fälle-Hostlabor](agenten-evals-tracing-dotnet.md#ausgeführter-host-vorabtest-ein-werkzeugvorschlag-ist-kein-auftrag).
4. **Rückmeldung verarbeiten.** Ein Fehler kann Anlass für eine Korrektur sein, ein Timeout ist kein Erfolg. Wiederholung hat ein Budget; bei einem unklaren Seiteneffekt zuerst Zustand prüfen statt blind erneut ausführen. [Wiederanlauf-Labor](workflow-checkpoints.md#ausgeführtes-crash-labor-zwei-verschiedene-zusagen).
5. **Artefakt abnehmen.** Einen Branch und exakten Head festhalten. Testbericht, Buildstatus und Diff müssen zu diesem Head gehören. Jemand oder ein separat kontrollierter Prozess führt mindestens den kritischen Check erneut aus und prüft, ob der Diff Scope und Architektur einhält.
6. **Integrieren.** Erst nach Freigabe auf den Zielbranch übernehmen. Wenn sich der Head, die Spezifikation oder eine sicherheitskritische Basis geändert hat, betroffene Prüfungen erneut durchführen. Der Agenttext „fertig“ darf den Status nicht allein umstellen.

Ein brauchbares Abnahmeprotokoll nennt mindestens: **Task-ID → Basis-SHA → Kandidaten-SHA → Testbefehl und Ergebnis → offene Grenzen → Freigabe.** Nach einer Unterbrechung kann ein neuer Worker damit weiterarbeiten, ohne zu raten, was im Chat gemeint war. Für viele Aufgaben lohnt sich ggf. ein persistenter Auftragsspeicher; für eine einfache Änderung reichen das Issue, der Git-Branch und die PR-Prüfungen.

## Mini-Labor: Warum ein grüner Smoke-Test nicht reicht

**Fakten:** [Quellcode](../../beispiele/csv-abnahme/Program.cs), Linux x64, .NET SDK 10.0.404, Strict Release-Build ohne Warnungen oder Fehler. Keine externen Pakete. Zwei getrennte Prozessstarts lieferten identische Ergebnisse. Vier synthetische Eingaben, überprüft gegen erwartete **Feldwerte und Feldzahl**; beim Parser zusätzlich auf vollständigen Verbrauch geprüft.

| Eingabe | `Split(',')` | `TextFieldParser` |
|---|---:|---:|
| Ungequotetes Feld | bestanden | bestanden |
| Komma innerhalb eines gequoteten Feldes | fehlgeschlagen | bestanden |
| Verdoppelte Anführungszeichen | fehlgeschlagen | bestanden |
| CRLF innerhalb des gequoteten Feldes | fehlgeschlagen | bestanden |

Der erste Fall allein ergibt einen grünen Smoke-Test für beide. Der Vergleich benutzt einen minimalen Stringsplit und `TextFieldParser` aus .NET; er testet keine Größenlimits, ungültigen Eingaben, Datenbankintegration oder alle CSV-Dialekte. Die Lehrfixture prüft bewusst auch, dass die mangelhafte Baseline nur 1/4 erreicht; Exitcode 0 bedeutet **erwartetes Laborergebnis**, nicht „beide Implementierungen produktionsreif“. Es wurde kein Modell auf den Task losgelassen.

```sh
dotnet run --project beispiele/csv-abnahme/CsvAbnahme.csproj -c Release
```

**Praxisübertragung:** Für eigene Tasks den wichtigsten beobachtbaren Test möglichst vor dem Agentenauftrag festlegen. Wähle wenigstens einen Fall, der die bekannte falsche Lösung tatsächlich zurückweist. In einem produktiven Import kommen fachliche Regeln, Ressourcenlimits und Fehlerstrategien hinzu; das Labor soll keinen vollständigen Import ersetzen.

## Quellen und Handbuchbezug

- [SWE-agent, Yang et al., Version 3](https://arxiv.org/abs/2405.15793v3): tatsächliche Schnittstelle für Werkzeuge und Feedback; die veröffentlichten Benchmarkwerte sind kein Nachweis für eigene Projektqualität.
- [Anthropic: Building effective agents](https://www.anthropic.com/research/building-effective-agents): Workflow-Pfade, agentische Toolwahl und Kosten/Nutzen der zusätzlichen Komplexität.
- [RFC 4180, Abschnitt 2](https://www.rfc-editor.org/rfc/rfc4180.html#section-2): verbreitetes CSV-Format; informatives RFC, kein Beleg dafür, dass jeder CSV-Export so aufgebaut ist.
- [Microsoft: TextFieldParser für .NET 10](https://learn.microsoft.com/en-us/dotnet/api/microsoft.visualbasic.fileio.textfieldparser?view=net-10.0).
- [Handbuch Kap. 7.3 Software Factories](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/03_Software_Factories.md) und [Kap. 12.3 Agent-Orchestrator](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/03_Agent-Orchestrator.md) unterscheiden Agent Loop, Task-Store, wiederholbare Gates und Integration. Hier ist derselbe Gedanke an einem bewusst kleinen Einzelauftrag konkretisiert.
