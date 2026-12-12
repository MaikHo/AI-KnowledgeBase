---
title: "Technische Grundlagen: Was beim Arbeiten mit einem Coding-Agenten passiert"
kind: guide
updated: 2026-12-12
tags: [agentic-ai, coding-agents, orchestration, evaluation, software-engineering]
---

# Technische Grundlagen: Was beim Arbeiten mit einem Coding-Agenten passiert

**Kurzurteil:** Zwei Fragen helfen mehr als drei starre Kategorien: Wer entscheidet über die Arbeitsschritte? Welche Nachweise braucht das Ergebnis? Dieselbe Runtime kann einen Prototyp ohne Codeprüfung oder einen auditierten Entwicklungsauftrag unterstützen. Der [Lesetext](vibe-coding-agentic-engineering.md) zeigt den Unterschied am CSV- und am B-Studio-Beispiel.

## Begriffe: Sprachgebrauch und Arbeitsdefinition

**Vibe Coding:** [Karpathys ursprünglicher Beitrag (2025)](https://x.com/karpathy/status/1886192184808149383) beschreibt einen Arbeitsmodus ohne systematische Prüfung der erzeugten Implementierung. [Collins](https://www.collinsdictionary.com/dictionary/english/vibe-coding) erfasst einen breiteren Gebrauch: KI erzeugt Code mit natürlichsprachlicher Anleitung; fehlende Prüfung ist dort kein Merkmal. Im Lesetext gilt ausdrücklich der engere, ursprüngliche Sinn.

**AI-assisted Software Engineering:** Hier der Oberbegriff für Softwareentwicklung mit KI-Unterstützung. Enger und anschaulicher ist „KI-Assistenz bei einzelnen Schritten“: Der Mensch führt, die KI ergänzt etwa Code oder Tests. Ein Produkt kann [Inline-Vorschläge](https://docs.github.com/en/copilot/responsible-use/inline-suggestions) und einen [delegierten Coding-Auftrag](https://blog.github.com/ai-and-ml/github-copilot/assigning-and-completing-issues-with-coding-agent-in-github-copilot/) zugleich anbieten; der Unterschied liegt im Arbeitsmodus.

**Agentic Software Engineering:** Als Arbeitsdefinition delegiert der Mensch ein Ziel mit Grenzen; ein Agent wählt innerhalb des Auftrags Zwischenschritte und Werkzeuge. Für **kontrollierte** agentische Entwicklung kommen messbare Kriterien, begrenzte Rechte, überprüfbare Ergebnisse und eine verantwortete Freigabe hinzu. [Karpathys Rückblick](https://x.com/karpathy/status/2019137879310836075) nennt „Agentic Engineering“ als bevorzugten Begriff, nicht als verbindliche Definition. [Anthropics Unterscheidung](https://www.anthropic.com/research/building-effective-agents) zwischen fest gekoppelten Workflows und dynamisch handelnden Agenten stützt die technische Seite der Arbeitsdefinition, nicht die gesamte Dreiteilung. Autonomie und Aufsicht sind getrennte Achsen: Ein autonomer Agent kann ohne Review arbeiten; ein Mensch kann streng prüfen, obwohl er kaum etwas delegiert.

## Fachregeln prüfen, nicht nur den sichtbaren Ablauf

[Michael Zuber beschreibt in seinem Beitrag](https://de.linkedin.com/posts/michael-zuber-71363277_saas-produktmanagement-ki-activity-7536871483495579648--ENX), warum ihn in der SaaS-Entwicklung Fachwissen aus der Kundenarbeit mehr beschäftigt als die Geschwindigkeit der Codeerzeugung. Das ist seine Praxiseinschätzung, kein Nachweis dafür, dass komplexe Anwendungen zuverlässig kopierbar sind oder dass Codequalität an Bedeutung verliert. Von außen beobachtete Abläufe können eine Regel nahelegen, beantworten aber nicht, welche Ausnahmen fehlen oder wer sie festlegt.

**Synthetisches Beispiel:** Eine Änderungsmaske sieht in beiden Implementierungen gleich aus. Bei einem offenen Vorgang darf der Betrag geändert werden; bei einem freigegebenen Vorgang soll stattdessen eine Korrektur entstehen, die den ursprünglichen Betrag unverändert lässt. Wenn die Demo nur den offenen Vorgang zeigt, sehen beide Lösungen richtig aus.

| Was festhalten? | Beispiel für den Auftrag |
| --- | --- |
| Fachbegriff und Quelle | „Freigegeben“ mit dem zuständigen Fachteam eindeutig definieren. Keine Bedeutung aus einer Schaltfläche erraten. |
| Normalfall und Gegenbeispiel | Offenen Vorgang ändern; bei freigegebenem Vorgang Original behalten und eine Korrektur verknüpfen. |
| Prüfort | Erwarteten Zustand der Geschäftsdaten prüfen, nicht nur die Bestätigung in der Oberfläche. |
| Klärfall | Ist das Verhalten bei widerrufener Freigabe offen, die Frage samt Beispiel im Ticket festhalten. Keine neue Regel erfinden. |

Die [Zusammenarbeit von Fachseite und Entwicklung](https://agilemanifesto.org/principles.html) und [eine gemeinsame Modellsprache, beschrieben von Martin Fowler](https://martinfowler.com/bliki/UbiquitousLanguage.html), liefern dafür die methodische Grundlage. Der Agent kann aus bestätigten Beispielen Tests vorschlagen. Ob das Beispiel fachlich richtig ist, entscheidet die verantwortliche Fachseite. Keine reale Geschäftsregel und kein ausgeführter Test. Quellen geprüft am 12.12.2026.

### Auch die Reihenfolge im Backlog ist eine fachliche Entscheidung

[Michael Albrecht](https://de.linkedin.com/posts/michael-albrecht-scrum_scrum-ki-productowner-activity-7536451032785145856-XLYu) schildert eine Backlog-Sichtung mit KI. Sie markierte unter anderem mögliche Dubletten und schlug sechs User Stories vor. Zwei verwarf er aufgrund geänderter Kundenprioritäten. Das ist ein Eigenbericht, keine Messung ihres allgemeinen Nutzens oder ihrer Fehlerquote. Der [Scrum Guide 2020, Abschnitt Product Owner](https://scrumguides.org/scrum-guide.html#product-owner) hält fest: Die Arbeit am Backlog kann delegiert werden, die Verantwortung für ein wirksames Backlog-Management bleibt beim Product Owner.

**Arbeitsregel für die Vorbereitung:** Einen Sortiervorschlag mit Original-ID, Grund, Informationsstand und ungeklärter Annahme ausgeben. Mögliche Dubletten als Kandidaten verlinken, nicht automatisch schließen. Bei einer neueren fachlichen Entscheidung oder unbekannter Priorität die Abweichung markieren, bevor der führende Tracker geändert wird. Beispiel: Ein Systemvorschlag priorisiert die Exportfunktion; die neuere Kundenentscheidung verlangt zuerst den Freigabeschritt. Die Gegenprobe für den Ablauf ist nicht ein schöner Text, sondern dass ein veralteter Vorschlag die neue Priorität nicht überschreibt. Quellenprüfung, kein eigener Scrum- oder KI-Test.

## Was steckt hinter dem Chat?

| Baustein | Aufgabe | Was er nicht garantiert |
|---|---|---|
| Modell | Wählt auf Basis des aktuell vorgelegten Kontexts einen nächsten Vorschlag: Text, einen Patch-Entwurf oder einen Tool Call. | Kennt nicht automatisch das gesamte Repository und hat keinen eigenen Beweis für Test- oder CI-Erfolg. |
| Harness / Agent-Runtime | Baut den Modellrequest auf, fügt Projektregeln und Werkzeugbeschreibungen hinzu, führt erlaubte Befehle in der Arbeitsumgebung aus und gibt Ergebnisse ans Modell zurück. | Ein angebotenes Tool ist noch keine Freigabe. Tool-Aufruf, erfolgreiches Ende und fachliches Ergebnis sind unterschiedliche Ereignisse. |
| Workspace und Git | Enthalten Ausführungszustand, Basis-SHA, Arbeitsdateien und Diff. Eine getrennte Arbeitskopie hält Änderungen vom Hauptbranch fern. | Ein Git-Branch ist keine Sandbox. Dateisystem-, Netzwerk- und Geheimniszugriff brauchen eine eigene Grenze. |
| Auftrags-/Statusspeicher, optional Orchestrator | Hält Auftrag, Versuch, Status, Abhängigkeiten und zugehörige Artefakte fest. Steuert bei Bedarf mehrere Worker, Wiederaufnahme und Budgets. | Chatverlauf, Log und Checkpoint beweisen keinen externen Seiteneffekt. Ein Scheduler ist für einen einzelnen kleinen Task nicht nötig. |
| Prüfinstanz | Führt benannte Checks am konkreten Head aus, prüft den Diff und begründet ein Votum. Die zuständige Instanz entscheidet über die Übernahme. | Grüne Checks gelten nur für das, was tatsächlich geprüft wurde. Selbstgeschriebene, gleichzeitig geschwächte Tests sind kein unabhängiger Nachweis. |

Die Trennung ist eine Arbeitsarchitektur, keine Zertifizierung. [Anthropics Übersicht](https://www.anthropic.com/research/building-effective-agents) unterscheidet fest vorgegebene Workflows von Agenten, die Zwischenschritte dynamischer wählen. [SWE-agent](https://arxiv.org/abs/2405.15793v3) ist ein konkretes Beispiel für eine Agent-Computer-Schnittstelle. Fähigkeiten und Standardrechte unterscheiden sich zwischen lokalen und Cloud-Runtimes und müssen an der eingesetzten Version geprüft werden.

## Ein echter Lauf als Folge beobachtbarer Übergänge

1. **Auftrag abgrenzen.** Anforderungen, Nichtziele, betroffene Architekturgrenzen, Abhängigkeiten und beobachtbare Akzeptanzkriterien klären. Basis-Commit, erlaubte Pfade, Testdaten und Freigabe festhalten. Ein Mensch kann den Auftrag bewusst ändern; ein externer Kommentar, Dokumenttext oder Buildlog ist keine neue Autorisierung.
2. **Kontext zusammenstellen.** Der Harness liefert nur einen Ausschnitt: relevante Projektregeln, Dateiinhalte, Tool-Schemas und jüngste Ergebnisse. Weitere Dateien werden lesend geholt. Zusammenfassungen sparen Kontext, ersetzen aber nicht die versionierte Spezifikation und die Artefakte.
3. **Vorschlag und Ausführung trennen.** Das Modell kann `run_tests` vorschlagen; die Laufzeit prüft Phase, Argumente und Rechte, startet ggf. einen Prozess und erfasst Exitcode, Ausgabe und Abbruch getrennt. Geprüfte Eingaben und eine begrenzte Tool-Auswahl helfen; sie ersetzen keine Host-Policy. [16-Fälle-Hostlabor](agenten-evals-tracing-dotnet.md#ausgeführter-host-vorabtest-ein-werkzeugvorschlag-ist-kein-auftrag).
4. **Rückmeldung verarbeiten.** Ein Fehler kann Anlass für eine Korrektur sein, ein Timeout ist kein Erfolg. Wiederholung hat ein Budget; bei einem unklaren Seiteneffekt zuerst Zustand prüfen statt blind erneut ausführen. [Wiederanlauf-Labor](workflow-checkpoints.md#ausgeführtes-crash-labor-zwei-verschiedene-zusagen).
5. **Artefakt abnehmen.** Einen Branch und exakten Head festhalten. Testbericht, Buildstatus und Diff müssen zu diesem Head gehören. Jemand oder ein separat kontrollierter Prozess führt mindestens den kritischen Check erneut aus und prüft, ob der Diff Scope und Architektur einhält.
6. **Integrieren und pflegen.** Erst nach Freigabe auf den Zielbranch übernehmen. Entscheidungen, Testgrenzen und offene Risiken so dokumentieren, dass die nächste Änderung darauf aufbauen kann. Wenn sich der Head, die Spezifikation oder eine sicherheitskritische Basis geändert hat, betroffene Prüfungen erneut durchführen. Der Agenttext „fertig“ darf den Status nicht allein umstellen.

Ein brauchbares Abnahmeprotokoll nennt mindestens: **Task-ID → Basis-SHA → Kandidaten-SHA → Testbefehl und Ergebnis → offene Grenzen → Freigabe.** Nach einer Unterbrechung kann ein neuer Worker damit weiterarbeiten, ohne zu raten, was im Chat gemeint war. Für viele Aufgaben lohnt sich ggf. ein persistenter Auftragsspeicher; für eine einfache Änderung reichen das Issue, der Git-Branch und die PR-Prüfungen.

**Klärungsregel für fehlendes Fachwissen:** Der Agent kann bekannte Regeln aus autorisierten Quellen sammeln, Widersprüche benennen und überprüfbare Kriterien vorschlagen. Wenn aber eine verbindliche Regel fehlt, bleibt der betroffene Schritt offen: etwa ob mehrdeutige Beträge abgewiesen oder als Entwurf zur Korrektur angeboten werden. Die Fachseite beantwortet diese Frage, nicht die Wahl von Parser, OCR oder Modell. Im Zweifel nur ein klar gekennzeichneter, reversibler Entwurf; Prüfdaten und Abnahme müssen die kritische Regel unabhängig abdecken.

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

## Softwarequalität: Welche Nachweise fehlen bei grüner CI?

Funktionale Korrektheit ist notwendig, aber keine Aussage über alle Qualitätsmerkmale. [ISO/IEC 25010:2023](https://www.iso.org/standard/78176.html) ist ein Referenzmodell für spezifizierbare und bewertbare Produktqualität, keine Vorschrift für einen Agentenprozess. [NIST SSDF](https://csrc.nist.gov/pubs/sp/800/218/final) beschreibt Sicherheitspraktiken, die in den bestehenden Entwicklungsprozess integriert werden können. Clean Code, dokumentierte Entscheidungen und Freigaberegeln sind Mittel dafür, keine Ersatzmetriken.

| Sorge | Ein prüfbarer Nachweis |
|---|---|
| Architektur, Modularität, Wartbarkeit | Den Aufrufpfad vom ViewModel zum Use Case verfolgen. Abhängigkeitsrichtung und Eigentümerschaft prüfen. Kann sich eine fachliche Änderung auf das zuständige Modul beschränken? |
| Testbarkeit | Eine Fachregel mit Fakes ohne UI oder Datenbank ausführen. Echte Bindings und Persistenz separat an ihren Integrationsgrenzen testen. |
| Sicherheit und Ressourcen | Einen unzulässigen Scope ohne Seiteneffekt ablehnen. Bei Abbruch oder Wechsel weder alte Ergebnisse anzeigen noch Ressourcen ungeklärt weiterlaufen lassen. |
| Dokumentation und Governance | Entscheidung, Alternativen und Restgrenzen dokumentieren. Festhalten, wer Änderungen vorschlagen, prüfen, integrieren und fachlich abnehmen darf. |

**Projektbefund, keine Studie:** In Maik’s B-Studio wuchs die Datei `WorkspaceViewModel.cs` von [638 Git-Textzeilen](https://github.com/MaikHo/MaiksB-Studio/blob/91c4dac70bcd72b43920c0f2ef999d582361ce4a/src/MaiksB.Studio/ViewModels/WorkspaceViewModel.cs) auf [1.370](https://github.com/MaikHo/MaiksB-Studio/blob/110f268a4b6931702f7b8cbb66a6b36cc062737f/src/MaiksB.Studio/ViewModels/WorkspaceViewModel.cs); ein Editor kann die leere Position nach dem letzten Zeilenumbruch mitzählen. Die [CI von PR #43](https://github.com/MaikHo/MaiksB-Studio/actions/runs/47625730708) war grün. Der Befund ist nicht die Länge: Trotz separater Core-Use-Cases verband die Präsentation weiterhin Workspace-Übergang, Quellen, Auswahl und Dokumentzustand. [Issue #45](https://github.com/MaikHo/MaiksB-Studio/issues/45) beschreibt die geforderte Verantwortlichkeitstrennung. Das belegt weder, dass kürzere Dateien automatisch besser sind, noch dass KI die Ursache war.

## Rollen ohne Pflicht zur Multi-Agenten-Architektur

Für kleine Änderungen genügt etwa: Ein Mensch definiert Auftrag und Abnahme, ein Agent liefert einen Branch mit Prüfnachweisen, der Mensch kontrolliert den Diff und entscheidet über den Merge. Bei größeren Änderungen können die Verantwortlichkeiten getrennt werden:

1. **Product Owner:** Klärt Ziel, Priorität und fachliche Abnahmebedingungen.
2. **Technical Lead oder Orchestrator:** Schneidet Aufgaben, begrenzt Rechte und koordiniert Abhängigkeiten. Ein automatischer Orchestrator ist optional.
3. **Coding Agent:** Liefert Implementierung, Diff und Prüfnachweise. Ein optionaler **Research Agent** bereitet Quellen und Alternativen vor und braucht dafür nicht dieselben Schreibrechte.
4. **Prüfinstanz:** Prüft unabhängig von der Behauptung des Implementierenden, zum Beispiel mit einem separat abgeleiteten Regressionstest am exakten Head. Eine zweite KI-Antwort allein ist kein unabhängiger Nachweis.
5. **Verantwortliche Abnahmeinstanz:** Entscheidet über die fachliche Freigabe. Die technische Berechtigung zum Merge ist davon zu unterscheiden.

Im B-Studio-Experiment legt der Product Owner die Kriterien fest, Codex implementiert, Dot koordiniert und prüft Code, Tests und CI, und ChatGPT liefert eine zusätzliche Review-Perspektive. Das ist eine mögliche Arbeitsteilung, keine Voraussetzung für kontrollierte Delegation. [Anthropic](https://www.anthropic.com/research/building-effective-agents) beschreibt einfache Agent-Loops und Orchestrator-Worker als unterschiedliche Muster. [SWE-agent](https://arxiv.org/abs/2405.15793v3) untersucht die Wirkung der Werkzeugschnittstelle in Benchmarks; die Studie belegt weder langfristige Wartbarkeit noch die Überlegenheit dieses Rollenmodells.

## Ein kleiner KI-Pilot braucht eine Stoppregel

**Praxisvorschlag, kein universeller Ablauf:** Vorhandenen Prozess verbessern, nicht bloß ein Modell einführen. Beispiel: Aus synthetischen Schemaänderungen einen **prüfbaren Dokumentationsentwurf** erzeugen lassen. Kein direkter Schreibzugriff auf die Quelle, keine automatische Veröffentlichung. Eine fachlich zuständige Person prüft am Originalbeleg, eine technisch zuständige Person betreut den Ablauf. Klärt vorab auch, wer den Pilot bei einem Fehler stoppen kann, wer entscheidet und welche manuelle Alternative dann weiterläuft.

| Entscheidung | Vor Beginn vereinbaren | Was als Beleg zählt |
| --- | --- | --- |
| Nutzen | Dieselben Fälle manuell und mit Assistenz bearbeiten; auch unklare oder fehlende Belege aufnehmen. | Fachlich akzeptierte Fälle, offene Aussagen und Nettozeit inklusive Prüfung, Korrektur und Nacharbeit. Nutzung allein ist kein Nutzen. |
| Freigabe und Fehler | Zulässige Daten, Werkzeuge, Zielsysteme und menschliche Kontrolle festlegen. Bei unzulässigem Zugriff oder falscher Veröffentlichung stoppen und den manuellen Weg nutzen. | Zuständigkeit plus nachweisbare Ablehnung und Rückweg. Das Modell darf weder Freigabe erteilen noch einen Fehler nur durch eine Meldung als erledigt erklären. |
| Änderung am Modell | Modell-/Providerrevision, Prompt/Template und Tool-Schema gemeinsam versionieren. Eine kleine repräsentative Stichprobe und die Negativfälle vor einem Wechsel wiederholen. | Akzeptanzkriterien und unbeabsichtigte Effekte gegen dieselbe Baseline prüfen. Bei Regression auf die zuletzt geprüfte Konfiguration zurück; Code, Prompt und Berechtigung nicht still gleichzeitig ändern. |

**Einordnung:** Wenige entscheidungsrelevante Metriken sind hilfreicher als Vollerfassung. Eine fachliche Daten- oder Rechtefrage muss vor dem Pilot geklärt sein; Lernschleifen, Messung und bessere Nutzerführung laufen innerhalb dieser Grenze parallel. Das [DORA AI Capabilities Model](https://dora.dev/ai/) liefert Befunde aus der Softwareentwicklung zu klaren Regeln und kleinen Schritten, keine universelle Erfolgszusage. Das [NIST GenAI-Profil, insbesondere MANAGE 4.1](https://nvlpubs.nist.gov/nistpubs/ai/NIST.AI.600-1.pdf#page=48) begründet Überwachung, menschliche Eingriffsmöglichkeiten, Behandlung von Vorfällen und Änderungen; es ist keine rechtliche Freigabe. Für die technische Wiederholung siehe [feste Eval-Fixtures und getrenntes Host-Orakel](agenten-evals-tracing-dotnet.md).

### Ein guter Anwendungsfall ist nicht automatisch bereit für einen Pilot

Im [Praxisbericht des Anthropic-Deployment-Teams vom 7. Dezember 2026](https://claude.com/de/resources/articles/how-anthropics-engineers-turn-ideas-into-ai-agents) sind fachliche Eignung und Bereitschaft zwei verschiedene Entscheidungen. Ein Ablauf kann Modellurteil sinnvoll nutzen und trotzdem warten müssen: etwa wenn niemand Grenzfälle fachlich abnehmen kann, der Rechteumfang ungeklärt ist oder kein manueller Rückfall feststeht. Das ist ein Erfahrungsbericht eines Anbieters, kein unabhängiger Vergleich und keine Quelle für eigene Kosten-, Zeit- oder Erfolgsprognosen.

**Konkrete Anwendung auf das synthetische Dokumentationsbeispiel:** Ein deterministischer Schema-Diff liefert die technische Faktenbasis. Nur das Erklären und Einordnen delegieren. Vor einem Freigabeversuch jeweils die Revision des Prüfsatzes, der Kriterien und der Konfiguration festhalten. Ein dokumentiertes Votum benennt diese Revisionen, die beurteilte Ausgabe und die zuständige Person. Werden neue Fehlerfälle entdeckt, dürfen sie den nächsten Prüfsatz verbessern; sie ändern nicht rückwirkend, wofür das alte Votum galt.

| Prüfstufe | Grenze und Beleg |
| --- | --- |
| Synthetischer Vergleich | Gleiche Fixture für Handarbeit, Skript und Agent, inklusive fehlender Fundstelle. Prüft den Vergleichsvertrag, erlaubt noch keinen echten Datenzugriff. |
| Schattenbetrieb, nur separat freigegeben | Der bisherige Prozess bleibt maßgeblich; der Agent erzeugt parallel einen Entwurf ohne produktive Schreibwirkung. Daten lesen und in Modellkontext oder Logs übernehmen ist trotzdem eine Verarbeitung und braucht einen eigenen erlaubten Scope. |
| Produktive Wirkung | Separate Freigabe mit fester Abnahmegrenze, benanntem Betriebsverantwortlichen und geübtem Rückfall. Gute mittlere Qualität verrechnet keine verbotene Aktion. |

Das ist ein Entwurf, kein hier ausgeführter Pilot. Für den getrennten Zustands- und Wirkungsnachweis siehe [Auftragsquittung und Checkpoints](workflow-checkpoints.md); für Replays und feste Prüforakel [das .NET-Eval-Labor](agenten-evals-tracing-dotnet.md).

## Quellen und Handbuchbezug

- [SWE-agent, Yang et al., Version 3](https://arxiv.org/abs/2405.15793v3): tatsächliche Schnittstelle für Werkzeuge und Feedback; die veröffentlichten Benchmarkwerte sind kein Nachweis für eigene Projektqualität.
- [Anthropic: Building effective agents](https://www.anthropic.com/research/building-effective-agents): Workflow-Pfade, agentische Toolwahl und Kosten/Nutzen der zusätzlichen Komplexität.
- [RFC 4180, Abschnitt 2](https://www.rfc-editor.org/rfc/rfc4180.html#section-2): verbreitetes CSV-Format; informatives RFC, kein Beleg dafür, dass jeder CSV-Export so aufgebaut ist.
- [Microsoft: TextFieldParser für .NET 10](https://learn.microsoft.com/en-us/dotnet/api/microsoft.visualbasic.fileio.textfieldparser?view=net-10.0).
- [Handbuch Kap. 7.3 Software Factories](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/03_Software_Factories.md) und [Kap. 12.3 Agent-Orchestrator](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/03_Agent-Orchestrator.md) unterscheiden Agent Loop, Task-Store, wiederholbare Gates und Integration. Hier ist derselbe Gedanke an einem bewusst kleinen Einzelauftrag konkretisiert.

Für einen wiederverwendbaren Auftrag mit Quellen, Beispiel, Gegenprobe und Nachweis siehe [KI-Agenten klare Aufträge geben](ki-agenten-klare-auftraege-geben.md).
