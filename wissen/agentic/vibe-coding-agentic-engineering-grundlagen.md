---
title: "Technische Grundlagen: Was beim Arbeiten mit einem Coding-Agenten passiert"
kind: guide
updated: 2026-12-31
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

### Roslyn: Syntaxbaum allein ist kein semantischer Nachweis

Ein C#-Code-Agent soll beispielsweise alle Aufrufe einer Methode finden, bevor er deren Signatur ändert. Eine Textsuche ist ein guter Einstieg; selbst ein korrekt geparster Syntaxbaum beweist aber noch nicht, welche überladene Methode oder welches Symbol ein bestimmter Aufruf meint. Der [Microsoft-Leitfaden zum SemanticModel](https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/work-with-semantics) beschreibt die dafür benötigte Compilation mit Referenzen, Quellen und Optionen. Die [Workspace-Schicht](https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/work-with-workspace) bildet zusätzlich den Projekt- und Solutionzusammenhang ab. Ein MCP-Tool kann diese APIs zugänglich machen; das Protokoll selbst liefert keine Compilersemantik und garantiert keine korrekte Projektauswahl.

**Eigene Praxisprobe (31.12.2026):** Linux x64, SDK 10.0.404, Runtime 10.0.15, tatsächlich geladene Roslyn-Assembly `5.9.0-1.26529.119+2ab2854867733112c84ac12c4273d7970ac3afdf` (Assembly-Angabe; der verlinkbare Originalcommit konnte nicht separat bestätigt werden). Ein vollständiges künstliches Programm enthält zwei `Read`-Overloads, einen Aufruf in einem Präprozessorzweig und einen Zweig mit unbekanntem Bezeichner. Im Versuch bleiben alle Quellbytes gleich; `CSharpParseOptions` aktiviert nur unterschiedliche Zweige. Die Auswertung ruft `SyntaxTree.GetDiagnostics()`, `Compilation.GetDiagnostics()` und `SemanticModel.GetSymbolInfo()` auf. Deren unterschiedliche Aufgaben sind im [API-Vertrag für GetDiagnostics](https://learn.microsoft.com/en-us/dotnet/api/microsoft.codeanalysis.compilation.getdiagnostics) und [ParseOptions](https://learn.microsoft.com/en-us/dotnet/api/microsoft.codeanalysis.csharp.csharpparseoptions) beschrieben.

| Aktive Symbole | Syntaxfehler | Compilerfehler | Tatsächlich gebundener Parametertyp |
| --- | ---: | --- | --- |
| keine | 0 | keine | System.Int32 |
| TEXT | 0 | keine | System.String |
| MISSING | 0 | CS0103 | kein Methodensymbol |

Der dritte Test ist die Negativkontrolle: Der Parser akzeptiert die grammatisch gültige Zeile, obwohl sie semantisch nicht auflösbar ist. Beide erfolgreichen Compilations binden trotz identischem Textbestand verschiedene Overloads. Zwei vollständige Läufe lieferten dieselbe Ausgabe (SHA256 `aa93d5b93fc29756ec06449225464b7210c95f08f8704775309976d4c9de97b2`). [Vollständiges C#-Projekt und Startbefehl](https://github.com/MaikHo/AI-KnowledgeBase/tree/main/beispiele/roslyn-projektkontext), [erwartete Ausgabe](https://github.com/MaikHo/AI-KnowledgeBase/blob/main/beispiele/roslyn-projektkontext/expected.txt).

**Prüfvertrag für einen Agenten:** Vor einem Rename, einer Fundstellenanalyse oder einer Änderung an einer öffentlichen API müssen Solution/Projekt, Revision beziehungsweise Arbeitsbaum, Ziel-Framework, Konfiguration, Präprozessorsymbole und Auflösungsfehler nachvollziehbar sein. Bei mehreren unterstützten Zielprofilen einzeln prüfen. Eine nicht aufgelöste Referenz ist kein Beleg dafür, dass es keine Verwendung gibt. Danach die relevante Projektkompilierung einschließlich Generatoren/Analyzern, den Diff und fachliche Regressionstests prüfen. `GetDiagnostics` allein deckt insbesondere keine erst beim Emit auftretenden Fehler ab. Diese Probe emittiert und startet das künstliche Programm nicht; sie lädt keine reale Solution, verwendet keinen MCP-Server und misst weder Agentengenauigkeit noch Tokenersparnis.

**Handbuchbezug:** [Kapitel 9.6 Review und Refactoring](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/06_Review_und_Refactoring.md) verlangt Kontext, relevante Dateien, reproduzierbare Befunde und separate Tests. Die Probe macht diese Forderung für C#-Symbolauflösung konkret. Keine widersprechende Aussage in der geprüften Kapitelstelle; kein Handbuch-Änderungsauftrag.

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

### Durchlaufzeit und Review-Kapazität getrennt betrachten

**Quellenextrakt, 29.12.2026:** [Florian Bader, Lunaris Digital Solutions, 25.12.2026](https://lunaris.digital/blog/articles/2026-12-25-der-engpass-wandert) behandelt die Arbeit zwischen Anforderungen, Architektur, Umsetzung, Prüfung und Betrieb. Der vollständig gelesene Praxisbeitrag liefert ein Prozessmodell und ein hypothetisches Rechenbeispiel, keine Messreihe einer eingesetzten Software Factory. Die relevante Erkenntnis für die Wissensbasis: Mehr Implementierungskapazität muss nicht zu mehr abgenommenen Änderungen pro Zeitraum führen.

| Aus dem Beitrag abgeleitete Arbeitsfrage | Übertragbare Konsequenz |
| --- | --- |
| Welche Tätigkeit begrenzt die Lieferung? | Zeit für Fachklärung, Ausführung, Wartezeiten vor Reviews, Nacharbeit und Freigabe separat erfassen. Nur einen belegten Engpass zuerst verbessern. |
| Wann lohnt sich Orchestrierung? | Wiederkehrende Aufgaben und Übergaben standardisieren. Für Einzeländerungen reicht oft ein abgegrenzter Coding-Auftrag. Feste, ausführbare Regeln gehören in bestehende CI-Checks, nicht in eine weitere Modellabfrage. |
| Wo endet die technische Prüfung? | Verifikation prüft die vereinbarten Anforderungen; fachlich verantwortete Validierung klärt, ob diese Anforderungen das gewünschte Verhalten beschreiben. Beides kann auseinanderfallen. |
| Was muss vor dem Coden geklärt sein? | Zielgruppe, gewünschter Effekt, Systemgrenzen und abhängige Fähigkeiten vor der Aufwandsschätzung benennen. Ungeklärte fachliche Randfälle zurückgeben, statt sie in Code *und* Tests zu erraten. |
| Wie wird Wissen wiederverwendbar? | Bestätigte Regeln und Architekturentscheidungen versionieren; wiederkehrende Ausführungsanleitungen als Skill pflegen. Nicht jede Korrektur ist eine dauerhafte Regel. Bei wiederholten gleichartigen Fehlern die Wissens- oder Prüflücke untersuchen, statt nur den nächsten Diff zu reparieren. |
| Wann darf eine Änderung weiterlaufen? | Risiko, Rücknehmbarkeit und Autorität bestimmen die nächste Freigabe. Technisch rückgängig zu machender Code bedeutet nicht, dass bereits ausgelöste fachliche Wirkungen zurückgenommen sind. Für Betrieb und Fehlerreaktion einen Verantwortlichen benennen. |

**Einordnung und Originalquellen:** Der [DORA-Bericht 2025](https://dora.dev/research/2025/dora-report/) formuliert KI als Verstärker des vorhandenen Entwicklungssystems; daraus folgt keine garantierte Produktivitätssteigerung. [Cucumber beschreibt BDD](https://cucumber.io/docs/bdd/) als gemeinsame Konkretisierung des erwarteten Verhaltens anhand von Beispielen. Das unterstützt einen vorab fachlich bestätigten Prüfsatz, aber nicht die Behauptung, BDD allein verhindere Fehler. [Spec Kit](https://github.com/github/spec-kit/blob/571736d35db0f0611f2faf90bc0703f2eb632670/.specify/memory/constitution.md) enthält in seinem eigenen Repository versionierte Projektgrundsätze, und der [Agent-Skills-Standard](https://agentskills.io/what-are-skills) beschreibt wiederverwendbare Anleitungen mit optionalen Ressourcen. Weder eine Constitution noch eine Skill-Datei erzwingt alleine den Schutz einer CI-Prüfung oder Tool-Berechtigung.

**Gemeinsame Fehlannahme als Gegenfall:** Zwei Clients wollen dieselbe knappe Ressource reservieren. Wenn beide Umsetzungs- und Review-Agenten fälschlich nur UI-Bestätigungen testen, kann der fachlich unzulässige doppelte Zuschlag trotzdem bestehen bleiben. Die Fachseite muss die Invariante und die zulässigen Fehlerausgänge vorab definieren. Ein externer Prüfsatz testet tatsächlichen gemeinsamen Zustand sowie Konkurrenz und Fehlschlag; er bleibt außerhalb des Schreibzugriffs des Umsetzungsagenten. Siehe [unabhängige Abnahme](ki-agenten-klare-auftraege-geben.md#unabhängige-abnahme-regeln-offenlegen-einzelne-prüffälle-getrennt-halten). Dies ist ein konstruiertes Beispiel, keine produktive Reservierung oder Aussage über eine konkrete Datenbankimplementierung.

**Rechenprüfung, keine Feldmessung:** Im verlinkten Lunaris-Beispiel reduziert sich eine hypothetische sequentielle Durchlaufzeit von zehn auf siebeneinhalb Tage, wenn nur die drei Tage Umsetzung auf einen halben Tag sinken (25 % statt einer sechsfachen End-to-End-Beschleunigung). Ein eigener vereinfachter Gegenfall rechnet sechs gleichzeitig bereitstehende Aufträge, mit je einem Coding- und Review-Platz, Review stets drei Tage, ohne Ausfälle oder weitere Prozesse; Review-Ende zählt im Modell unmittelbar als Integration. Die Berechnung verwendet für jedes Ticket `coding_end = previous_coding_end + coding_duration`, `review_start = max(coding_end, previous_review_end)`, `review_end = review_start + 3`; die Wartezeit vor Review ist die Differenz zwischen Start und Coding-Ende. Exakt mit Python-Bruchrechnung nachgerechnet:

| Variante | Integrationszeitpunkte in Tagen | Summe Wartezeit vor Review | Abstand aufeinanderfolgender Abschlüsse |
| --- | --- | --- | --- |
| Coding 2 Tage | 5, 8, 11, 14, 17, 20 | 15 Tage | 3 Tage |
| Coding 0,5 Tage | 3,5; 6,5; 9,5; 12,5; 15,5; 18,5 | 37,5 Tage | 3 Tage |

Obwohl das erste und letzte Ticket früher fertig sind, bleibt die nach Anlaufphase erreichbare Rate im Modell gleich. Die Warteschlange vergrößert sich; noch mehr Coding-Worker lösen diesen modellierten Review-Engpass nicht. Das Ergebnis gilt für diese Annahmen, nicht für reale, variable Teams oder Fälle mit überlappender Arbeit.

**Messplan statt Effizienzversprechen:** Für einen Pilot ähnliche kleine Änderungstypen vorab definieren und Ende-zu-Ende-Auftragsdauer bis fachlicher Abnahme bzw. tatsächlicher Lieferung, Warte- und Bearbeitungszeit je Stufe, offene Review-Warteschlange, Nacharbeit, fehlgeschlagene Läufe, Eingriffe und Kosten erfassen. Nutzungs- und Qualitätsmetriken gemeinsam betrachten. Die [DORA-Delivery-Metrik Change Lead Time](https://dora.dev/guides/dora-metrics/) beginnt dagegen beim Commit und endet beim Produktionsdeployment; sie ist nicht identisch mit der hier betrachteten Dauer ab Fachanforderung. Auch DORA-Deployments sind nicht automatisch einzelne fachliche Aufträge. Vor dem Vergleich klare Eintritts-/Endpunkte, Beobachtungsfenster, gleiche Qualitätsschwelle und Stopps für irreversible Risiken bestimmen.

Die [METR-Originalstudie von Juli 2025](https://metr.org/blog/2025-07-10-early-2025-ai-experienced-os-dev-study/) randomisierte 246 eigene Aufgaben erfahrener Open-Source-Entwickler (16 Teilnehmer): KI-erlaubte Aufgaben dauerten im untersuchten frühen-2025-Setting im Mittel 19 % länger, während die Entwickler danach subjektiv weiterhin glaubten, schneller gewesen zu sein. Nicht übertragen auf heutige Agenten, beliebige Projekte oder ganze Lieferketten. Im [METR-Update vom Februar 2026](https://metr.org/blog/2026-02-24-uplift-update/) erläutern die Forschenden Auswahlverzerrungen bei Teilnehmern und Aufgaben sowie Probleme der Zeitzuordnung bei parallelen Agenten. Die späteren Schätzungen sind deshalb keine belastbare aktuelle pauschale Beschleunigungsrate. Reale Leistungsverbesserungen, Fachqualität und Betriebskosten müssen im konkreten Prozess nachgewiesen werden.

### Empirische Gegenprobe: Mehr Starts sind nicht mehr Abschlüsse

**Quellenprüfung am 30.12.2026:** Das [Working Paper von Lyttelton, Massenkoff und Wilmers (Dezember 2026), Abb. 2, Tab. S2–S3](https://www.anthropic.com/research/working-papers/2026-03/coding-agents-in-the-social-sciences.pdf) untersuchte 1.208 quantitative Sozialwissenschaftler an nordamerikanischen Hochschulen. Von 960 zuvor nicht regelmäßig mit Coding-Agenten arbeitenden Teilnehmern erhielten zufällig 400 zwei Monate Claude-Max-Zugang und ein Tutorial. Die nach sechs Monaten erhobenen Resultate vergleichen die Zuteilung, nicht eine erzwungene Nutzung; auch Kontrollteilnehmer konnten Agenten verwenden. Die 248 frühen Nutzer wurden nicht randomisiert.

| Primäre Zielgröße (790 Beobachtungen) | Effekt der Zuteilung, publiziert | Eigene ungefähre 95-%-Wald-Spanne |
| --- | --- | --- |
| Neu begonnene empirische Projekte | +13,6 % | +3,9 bis +24,4 % |
| Herausgegebene Arbeiten (Working Papers, Erst- und Wiedereinreichungen) | +3,5 % | −6,5 bis +14,7 % |

Die zweite Spanne enthält Null: Ein zusätzlicher Abschlussgewinn ist nicht statistisch nachgewiesen; das bedeutet weder einen exakt fehlenden Effekt noch schließt es spätere Gewinne aus. Bei der beobachteten Early-Adopter-Gruppe lagen die Schätzungen unter der Hauptspezifikation höher (+24,3 % Starts, +27,5 % herausgegebene Arbeiten); alternative Kontrollen verändern sie deutlich. Diese Unterschiede belegen keine kausale Wirkung. Papierqualität und hypothetischer Aufwand wurden durch ein LLM bewertet, nicht durch eine unabhängige fachliche Endabnahme. Die Studie ist ein Working Paper in einem bestimmten Forschungsfeld, mit begrenzter Beobachtungszeit und freiwilliger Panelteilnahme.

**Eigene Rechenprüfung:** Die Log-Koeffizienten und Standardfehler aus Tab. S2, Spalten 2 und 4, mit Python umgerechnet:

```python
from math import expm1

for beta, se in ((0.128, 0.046), (0.035, 0.052)):
    print([round(100 * expm1(x), 1)
           for x in (beta, beta - 1.96 * se, beta + 1.96 * se)])
```

Ergebnis: `[13.7, 3.9, 24.4]` und `[3.6, -6.5, 14.7]`. Rundung der publizierten Koeffizienten erklärt die kleinen Abweichungen zu den Tabelleneffekten. Das sind Näherungen mit Normalquantil und bereits publizierten Standardfehlern, keine aus Individualdaten erneut geschätzten Effekte oder reproduzierte Randomisierung.

**Übertragung als Messvorschlag, nicht als Softwareentwicklungs-Benchmark:** Ein schnellerer Coding-Schritt ist nützlich, kann aber die nächste nicht beschleunigte Stufe belasten. In einem Pilot mit einem festgelegten Arbeitsbestand messen:

- Pro fachlicher Auftrags-ID zunächst Aufnahme und verbindliche Akzeptanzkriterien festhalten; Implementierung, Review, Integration und Auslieferung getrennt zeitstempeln.
- In demselben Zeitfenster gestartete und akzeptierte Aufträge, Überhang zu Beginn und Ende sowie Alter wartender Arbeiten ausweisen. Abschlüsse aus dem Altbestand nicht als Quote der in diesem Fenster begonnenen Aufgaben ausgeben; hierfür eine feste Startkohorte über genügend Zeit beobachten.
- Bei wachsendem Überhang zuerst die tatsächlich limitierende Stufe ermitteln. Neue Starts begrenzen, wenn vorhandene Arbeiten an Review oder Abnahme warten; Sicherheitsgates und Qualitätsanforderungen bleiben bestehen.
- Erst nach einem Vergleich mit gleicher Auftragsklasse, gleicher Definition von fertig und vergleichbarem Beobachtungszeitraum eine Verbesserung des Gesamtprozesses behaupten.

Die Studie misst keine Software-Merges, kein lokales Modell und keine Wirkung eines bestimmten Worker-Limits. Der oben beschriebene Messvorschlag muss im jeweiligen Prozess noch erprobt werden. [Begleitbericht der Autoren vom 07.12.2026](https://www.anthropic.com/research/social-science-rct).

**Handbuchabgleich:** [Kapitel 7.3, Software Factories](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/03_Software_Factories.md) unterscheidet bereits akzeptierte Änderungen pro Zeit von gleichzeitig aktiven Agenten, enthält Nacharbeitsquote und unabhängige Gates. Der Extrakt vertieft die Messgrenzen, ohne das Handbuch als Messstudie zu behandeln. Kein nachgewiesener Widerspruch, kein Handbuchänderungsauftrag. Weitere [Stückkosten und Kapazitätsgrenzen](factory-zugangswege-und-stueckkosten.md).

### Eine sinkende Revert-Rate ist nicht dasselbe wie weniger Rückarbeit

**Quellenstand 31.12.2026:** [Mohamed Hegazy, Claude Code Engineering, 08.12.2026, Abb. E](https://claude.dev/blog/our-prs-doubled-every-45-days/) nennt für Juni bis Oktober 2026 über die untersuchten Claude-Repositories einen Rückgang von 4,9 auf 1,6 zusammengeführten Reverts je 1.000 zusammengeführte Änderungen bei mehr als siebenfacher Änderungsmenge. Fehlerbehebungen ohne Revert (Fix-forwards) sind in Abb. E nicht gezählt. Der Bericht beschreibt außerdem gestaffelte Freigaben, Evals mit zurückgehaltenen historischen Fällen und tägliche Qualitätsbeobachtung nach dem Merge. Das sind interne Anbieterbeobachtungen; mehrere Änderungen am Prozess liefen gleichzeitig. Daraus folgt keine isoliert gemessene Wirkung eines bestimmten Review-Tools, keine Aussage über eigene Projekte und insbesondere keine Sicherheit für ungeprüfte Änderungen.

**Eigene Rechenprobe, künstliche Mengen:** Bei siebenfacher Menge kann eine Rate, die um rund zwei Drittel gefallen ist, zu deutlich mehr absoluten Reverts führen. Die folgenden Zahlen sind keine rekonstruierten Anthropic-PR-Zahlen.

| Vergleich | Änderungen | Reverts | Reverts je 1.000 |
| --- | ---: | ---: | ---: |
| A (synthetische Basis) | 10.000 | 49 | 4,9 |
| B (gleiches Volumen, niedrigere Rate) | 10.000 | 16 | 1,6 |
| C (siebenfaches Volumen, niedrigere Rate) | 70.000 | 112 | 1,6 |

Mit Python-Standardbibliothek und exakter Bruchrechnung geprüft:

```python
from fractions import Fraction

a, b, c = (10_000, 49), (10_000, 16), (70_000, 112)
def rate(pair):
    total, reverts = pair
    return Fraction(1_000 * reverts, total)

assert rate(a) == Fraction(49, 10)
assert rate(b) == rate(c) == Fraction(8, 5)
assert b[1] < a[1] < c[1]
assert Fraction(c[1], a[1]) == Fraction(16, 7)
assert rate(a) / rate(c) == Fraction(49, 16)
```

Der Grenzfaktor für gleiche absolute Zahl ist in der Rechnung 49/16 (3,0625). Bei C liegen trotz niedrigerer Rate rund 2,29-mal so viele Reverts vor. Das misst keine Stunden oder Schadenshöhe. Die veröffentlichten Raten sind zudem gerundet; ohne die exakten Zähler, Nenner, Zeitfenster und Zuordnungen kann daraus keine exakte tatsächliche Anzahl hergeleitet werden. Für reale Ereignisse kann ein Revert mehrere frühere Änderungen betreffen oder außerhalb des Beobachtungsfensters landen.

Die [DORA-Definitionen](https://dora.dev/guides/dora-metrics/) unterscheiden die Change Fail Rate (Anteil fehlerhafter Deployments mit notwendiger unmittelbarer Intervention) von der Deployment Rework Rate (Anteil ungeplanter Deployments aufgrund von Produktionsvorfällen). Beide verwenden Deployments als Bezugsgröße, nicht GitHub-Merges. Eine Revert-Rate ist deshalb keine austauschbare DORA-Metrik. Auch weniger menschliche Reviews beweisen für sich keine höhere Qualität.

**Konkreter Kontrollkreis für die eigene Software Factory** (Messvorschlag, nicht ausgeführter produktiver Pilot):

- Vor Integration: Scope, unveränderliche Akzeptanzkriterien, exakter geprüfter Commit, unabhängige Tests und risikobezogene Freigabe. Ein Prüfergebnis ist keine neue Berechtigung.
- Nach Integration: akzeptierte Aufträge und ausgelieferte Änderungen, Reverts, Fix-forwards, Vorfälle, Wiederherstellungszeit und tatsächlichen Aufwand getrennt zählen. Definiere vorab die Zuordnung zu einer Änderung und ein Beobachtungsfenster; erfasse auch Fälle, deren Ausgang noch unbekannt ist.
- Bei sinkender Rate, aber wachsender absoluter Nacharbeit: Ursachen und Aufwand nach Änderungsklasse untersuchen, bevor die Zahl paralleler Starts erhöht wird. Kleine Stichproben, geänderte Fallmischung und verzögerte Vorfälle können Vergleiche verzerren.
- Automatisierte Freigaben zuerst ohne neue Schreibrechte beobachten und an einem festgehaltenen Satz mit bekannten Fehlern sowie gültigen Kontrollen auswerten. Vor einer tatsächlichen Freigabeänderung muss der zuständige Verantwortliche die verbleibenden Fehler und Risiken beurteilen.

Das ergänzt [Handbuch Kap. 7.3](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/03_Software_Factories.md): Dort gelten akzeptierte Integration, Dauer und Nacharbeitsquote bereits als getrennte Kennzahlen. Die zusätzliche Rechenprobe ändert weder ein Freigaberecht noch einen Qualitätsmaßstab.

## Quellen und Handbuchbezug

- [SWE-agent, Yang et al., Version 3](https://arxiv.org/abs/2405.15793v3): tatsächliche Schnittstelle für Werkzeuge und Feedback; die veröffentlichten Benchmarkwerte sind kein Nachweis für eigene Projektqualität.
- [Anthropic: Building effective agents](https://www.anthropic.com/research/building-effective-agents): Workflow-Pfade, agentische Toolwahl und Kosten/Nutzen der zusätzlichen Komplexität.
- [RFC 4180, Abschnitt 2](https://www.rfc-editor.org/rfc/rfc4180.html#section-2): verbreitetes CSV-Format; informatives RFC, kein Beleg dafür, dass jeder CSV-Export so aufgebaut ist.
- [Microsoft: TextFieldParser für .NET 10](https://learn.microsoft.com/en-us/dotnet/api/microsoft.visualbasic.fileio.textfieldparser?view=net-10.0).
- [Handbuch Kap. 7.3 Software Factories](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/03_Software_Factories.md) und [Kap. 12.3 Agent-Orchestrator](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/03_Agent-Orchestrator.md) unterscheiden Agent Loop, Task-Store, wiederholbare Gates und Integration. Hier ist derselbe Gedanke an einem bewusst kleinen Einzelauftrag konkretisiert.

Für einen wiederverwendbaren Auftrag mit Quellen, Beispiel, Gegenprobe und Nachweis siehe [KI-Agenten klare Aufträge geben](ki-agenten-klare-auftraege-geben.md).
