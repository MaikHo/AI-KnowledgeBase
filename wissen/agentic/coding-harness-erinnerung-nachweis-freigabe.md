---
title: "Coding-Harness: Erinnerung, Nachweis und Freigabe trennen"
kind: guide
updated: 2026-12-06
tags: [agentic, coding-agenten, opencode, evaluation, architektur]
---

# Coding-Harness: Erinnerung, Nachweis und Freigabe trennen

**Kurzentscheidung:** Ein Agent darf bei der Arbeit an Regeln erinnert werden. Ob er einen Lauf abschließen oder Änderungen integrieren darf, entscheidet aber ein anderer Mechanismus. Ein angehängter Hinweis, eine plausible Modellantwort und ein nachweisbarer Zustand sind drei verschiedene Dinge.

## Was die Beispiele tatsächlich zeigen

Statische Sichtung der unten verlinkten Commit-Stände. Kein fremdes Skript, Plugin, Modell oder Build ausgeführt. Die Beispiele stammen aus Workshops bzw. Demos, nicht aus einer vergleichbaren Messreihe.

| Quelle | Direkt im Repository beobachtet | Für eigene Systeme ableitbar |
|---|---|---|
| [Mistral/OpenCode-Harness](https://github.com/DavidTielke/mistral-3.5-opencode-harness/blob/59d8186b79f0cf10a6b9fdb688e45e0534b4d35a/README.md) | [Plugin](https://github.com/DavidTielke/mistral-3.5-opencode-harness/blob/59d8186b79f0cf10a6b9fdb688e45e0534b4d35a/project/.opencode/plugins/workflow-reminder.js) ergänzt nach bestimmten Tool-Aufrufen einen Hinweis im Ergebnis und fängt eigene Fehler ab. Separat beschreibt ein [Verifikationsagent](https://github.com/DavidTielke/mistral-3.5-opencode-harness/blob/59d8186b79f0cf10a6b9fdb688e45e0534b4d35a/project/.opencode/agents/verify-app.md) die laufende App zu prüfen. Das README berichtet über einen erfolgreichen Build mit toten Bedienelementen; der Bericht wurde hier nicht nachgestellt. | Reminder als Bedienhilfe behandeln. Laufzeitprüfer mit kleinem Scope einsetzen und den sichtbaren oder persistierten Effekt prüfen, nicht nur den HTTP-Status oder die Antwort. Drei unabhängige Dinge: Documentation Retrieval, Prüfung und Freigabe. |
| [Agent-Workshop `agent-demo`](https://github.com/DavidTielke/agent-demo/blob/dd19904f4577745346fbecbea24d2f08483026c7/README.md) | Neutrale Agentenbeschreibungen, Projektkonfiguration und Testprojekt liegen getrennt. Die [Backend-Verifikationsspec](https://github.com/DavidTielke/agent-demo/blob/dd19904f4577745346fbecbea24d2f08483026c7/Agent-Dev-Project/specs/backend-developer-agent/verifikation.md) nennt drei Analyseebenen, enthält im geprüften Stand aber TODO-Regeln. | Agentenvertrag und Projektparameter trennen; ein dokumentiertes Prüfwerkzeug erst als aktiv zählen, wenn es ausgeführt wird und Gegenbeispiele tatsächlich ablehnt. Keine unbesehenen Lizenz- oder Reifeannahmen. |
| [Software-Factory-Workshop](https://github.com/DavidTielke/KI-f-r-Entwickler---03-11-26/blob/0ccfc44251c10ca7a9379e49358807d01aff536f/docs/dev/01%20Systemarchitektur.md) | [Recovery-Code](https://github.com/DavidTielke/KI-f-r-Entwickler---03-11-26/blob/0ccfc44251c10ca7a9379e49358807d01aff536f/code/factory/server/runs.js#L97-L108) kennzeichnet beim Neustart laufende oder wartende Runs als fehlgeschlagen und persistiert dies. Die [Agentenanbindung](https://github.com/DavidTielke/KI-f-r-Entwickler---03-11-26/blob/0ccfc44251c10ca7a9379e49358807d01aff536f/code/factory/server/agent.js#L128-L155) startet Claude als Kindprozess ohne CLI-Sessionpersistenz. | Ein explizit fehlgeschlagener, rekonstruierbarer Lauf ist besser als ein falsches „fertig“. Das ist nicht dasselbe wie Weiterlaufen ab Checkpoint. Eine lokal gestartete CLI ist außerdem kein Nachweis lokaler Inferenz oder einer Prozesssandbox. |
| [Training-Kit](https://github.com/DavidTielke/Traning-KIT-AI-for-Developers/blob/6bcb3bdc4e3017d59d4d58851742af47a70023ac/_ideas.md) | `_ideas.md` beschreibt einen Dialog mit bestätigter Idee und nachgelagerten Specs. Direkte, ausreichend konkrete Arbeitsaufträge werden davon unterschieden. | Idea Intake mit Definition of Ready nur dort einsetzen, wo wirklich Entscheidungen fehlen. Kein Pflichtformular für eine eindeutige kleine Änderung. |
| [Local-AI-Workshop](https://github.com/DavidTielke/NATO_Local_AI-Workshop/tree/5aeb0c746071c3442d5e1c8b70ebd5e9f455a094) | Die [Angular-Verdrahtung](https://github.com/DavidTielke/NATO_Local_AI-Workshop/blob/5aeb0c746071c3442d5e1c8b70ebd5e9f455a094/code/frontend/src/app/app.config.ts) verwendet standardmäßig `MockPersonsApi`; daneben gibt es einen HTTP-Adapter und OpenCode-Workshopmaterial. | Ein UI-Lauf mit Fake kann Interaktion prüfen, aber nicht die echte API oder den Store. Den verwendeten Adapter im Nachweis nennen. |
| [Ki_Demo](https://github.com/DavidTielke/Ki_Demo/blob/b878f2108e270442fee9a0a100325d0afa19e33f/README.md) | Konkrete Personen-/Haustier-Anwendung mit .NET, React, Specs und Harness. | Anschauungsmaterial für nachvollziehbare Anforderungen und mehrere Schichten; kein zusätzlicher Nachweis für eine zuverlässige Agentenlaufzeit. |

## Ein nachprüfbares Gate entwerfen

Beispiel **„Speichern übernimmt den eingegebenen Namen“**:

1. **Reminder:** Bei Änderung am Formular den Agenten auf den passenden E2E-Test hinweisen. Ein ausgelassener Hook muss die Integrationsentscheidung unverändert lassen.
2. **Beobachtung:** Test startet App und Backend mit frischem Teststore. Er speichert einen eindeutigen synthetischen Marker über die öffentliche UI und lädt ihn in einer neuen Sitzung erneut. Deploy- oder Build-Erfolg ist kein Ersatz. Ein Stub des Backends ist ein anderer Test und entsprechend zu kennzeichnen.
3. **Gate:** Der Host/CI akzeptiert nur den Testnachweis für den exakten Commit und die vereinbarte Umgebung. Negativkontrolle: Speichern auf No-op stellen, ohne den Build zu brechen; der Test muss rot werden. Ein Modell darf das fehlende Ergebnis nicht per Text ersetzen.
4. **Freigabe:** Eine verantwortliche Person bewertet Architektur und verbleibende Grenzen unabhängig vom Testergebnis. Nach Dienstneustart dürfen unbekannte Seiteneffekte nicht blind erneut ausgeführt werden: [Workflow-Checkpoints](workflow-checkpoints.md) und [revisionsgebundene Freigaben](freigaben-einmalig-dotnet.md).

Das ist ein **Versuchsentwurf**, kein hier ausgeführter Test. Praktischer Bezug: [Evals und Tracing mit getrenntem Effekt-Nachweis](agenten-evals-tracing-dotnet.md). Für OpenCode-Plugins zuerst die [offizielle Plugin-Dokumentation](https://opencode.ai/docs/plugins/) und [Berechtigungsreferenz](https://opencode.ai/docs/permissions/) der eingesetzten Generation prüfen. Das Workshop-Beispiel referenziert unter anderem `bash` und ein festes Windows-Setup und ist kein unveränderter Drop-in. Die Rollenkonfiguration einer CLI ist keine Betriebssystem-Sandbox. In keinem der sechs geprüften Git-Bäume fand sich eine Lizenzdatei; daher verlinken, nicht kopieren oder als zur Wiederverwendung freigegeben behandeln.

## Diff-basierte Zusatzprüfungen: vom Verdacht zum Beleg

**Quellenbefund (06.12.2026):** Im [Verifikationsbericht des Claude-Code-Teams](https://claude.dev/blog/how-the-claude-code-team-thinks-about-verification/) lösen bestimmte Änderungen gezielte Prüffragen aus. Bei Änderungen an Sitzungsformaten wird zum Beispiel die Rückwärtskompatibilität beim Fortsetzen alter Sitzungen geprüft. Code Owner verantworten ihre Checkregeln; E2E-, Property- und Differentialtests liefern unterschiedliche Belege. Das ist ein Hersteller-Praxisbericht, keine Garantie für ein Agentenprodukt und kein Grund, unseren unabhängigen Review zu streichen.

Beim [Rust-Umbau der Messages API](https://www.anthropic.com/research/migrating-api-to-rust) hat Anthropic das Modell nur einmal ausgeführt und dessen Ausgabe an die neue Implementierung wiedergegeben. Der schrittweise Vergleich vor und nach der Inferenz deckte Abweichungen ab, die ein erfolgreicher Request oder ein grüner Testbestand übersah. Als Diag­nosedaten verwendete das Team u. a. den ersten abweichenden Schritt und strukturelle Merkmale statt Anwendertext. Das zeigt, wie ein Modelllauf aus dem Vergleich herausgehalten werden kann; es beweist weder, dass ein übernommenes Altverhalten fachlich richtig ist, noch dass reine Metadaten grundsätzlich frei von Datenschutzrisiken sind.

**Übertragbares kleines Raster (Entwurf, kein Testlauf):**

| Änderung | Zusatzprüfung | Abnahmekriterium |
|---|---|---|
| Persistenzschema oder Session-Decoder | Versionierte Alt-Fixture und aktuelle Fixture separat laden. Einen noch nicht abgeschlossenen Task mit stabiler ID in einen neuen Prozess übernehmen. | Vorhandene Felder und Status bleiben erhalten; unbekannte Versionen werden sichtbar abgewiesen. |
| Freigabe- oder Rechteprüfung | Dieselbe aufgezeichnete Modellantwort gegen beide Hostversionen und die Fälle gültige, fehlende und veraltete Freigabe abspielen. | Freigabe und persistente Wirkung separat prüfen. Fehlende Freigabe im Altformat darf nicht zu Autorisierung werden, selbst wenn der Alt-Decoder dies erlaubte. |
| UI- oder Adaptergrenze | Einen repräsentativen Ablauf am tatsächlich geänderten Adapter ausführen. | Nachweis über Wirkung aus dritter Beobachtung, etwa frisch geladener Store oder UI; Mock und echter Adapter klar unterscheiden. |

**Prüfregeln:** Allgemeine Tests laufen unabhängig von der Diff-Auswahl. Diff-Trigger ergänzen sie; eine nicht sicher klassifizierbare Änderung ist kein Grund, Prüfungen auszulassen. Nur zuvor benannte nichtfachliche Felder (z. B. ein Zeitstempel) im Vergleich normalisieren, niemals Identität, Entscheidung oder Wirkung. Vergleichsregeln und Fixture versionieren; den Nachweis an Commit, Testversion und Versuchsumgebung binden. Bestehende [Wiederanlauf-](workflow-checkpoints.md) und [Freigabeversuche](freigaben-einmalig-dotnet.md) liefern Bausteine für dieses Raster. Der neue Vergleich selbst wurde nicht ausgeführt.

**Weitere lohnende Primärquellen:** [Langzeit-Harnesses](https://www.anthropic.com/research/effective-harnesses-for-long-running-agents) für überprüfbare Übergaben zwischen Sessions; [Managed-Agents-Architektur](https://www.anthropic.com/research/managed-agents) für die Trennung von Sitzungslog, Ausführungsloop und Sandbox; [Agent Memory](https://www.anthropic.com/research/components-of-agent-memory) für selektive Erinnerung im Unterschied zur Kontextkompression. Die Architektur eines gehosteten Dienstes ist Anschauungsmaterial, keine Voraussetzung für einen lokalen .NET-Host. Wissensnotizen, Kontext und autoritative Freigaben bleiben getrennt.

## Sitzungslog ist kein Agentengedächtnis und kein Checkpoint

**Quellenbefund (06.12.2026):** [Anthropic beschreibt](https://www.anthropic.com/research/components-of-agent-memory) ein durchsuchbares Sitzungsprotokoll, einzelne Memory-Notizen, abgeleitete Darstellungen wie Wikis und einen kleinen, vorab injizierten Kontext als verschiedene Ebenen. Eine nachgelagerte Auswertung korrigierte im dokumentierten Spielversuch eine falsche Notiz anhand des Sitzungsprotokolls. Das ist ein Herstellerbeispiel, keine allgemeine Korrektheitsgarantie: Ein Log kann auch falsche Modellbehauptungen enthalten. Bei einem Vertragsbenchmark enthielt der aus dem ersten Wiki generierte Brief 41 von 57 bewerteten Fakten. Nach der Umstellung auf getrennte Seiten pro Vertrag und wörtliche Belege erfüllte der Brief 57 von 57 Kriterien. Der Bericht nennt konkurrierende Wiki-Schreibvorgänge als Teil des Problems; weil zugleich Organisation und Belegstrategie geändert wurden, ist die Wirkung der Änderungen nicht einzeln isoliert. Keine eigene Messung.

[Managed Agents](https://www.anthropic.com/research/managed-agents) liefert ein Architekturbeispiel für die Trennung von Sitzung, Ausführung und Werkzeugumgebung. Im [Langzeit-Harness](https://www.anthropic.com/research/effective-harnesses-for-long-running-agents) bleiben Fortschrittsdatei, Git-Historie und ein Starttest relevant, auch wenn lange Modellkontexte komprimiert werden. [Handbuch 8.1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/01_Ged%C3%A4chtnis.md) empfiehlt Herkunft, Version, Geltungsbereich und Korrekturmöglichkeit; [7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) grenzt Ereignisprotokolle von einer konsistenten Wiederaufnahme ab.

**Entwurf für einen lokalen .NET-Harness:**

| Ebene | Vertrag |
|---|---|
| Sitzungslog | Beleg über beobachtete Eingaben, Tool-Ergebnisse und Entscheidungen. Quelle und Akteur mitführen. Nicht jedes Ereignis ist wahr, aktuell oder zur Weitergabe freigegeben. |
| Gedächtnisprojektion | Revidierbarer Index aus belegten Aussagen. Je Aussage stabilen Schlüssel, Scope, Belegreferenz und Revision halten. Nur auf Basis der gelesenen Revision schreiben. Bei Konflikt neu lesen und fachlich auflösen, nicht blind überschreiben. |
| Injizierter Kontext | Kleine Auswahl zum Zeitpunkt des Abrufs. Vor der Übergabe an das Modell Scope, Gültigkeit und aktuelle Revision anhand der Quelle bzw. des autoritativen Stores prüfen. Bei Unsicherheit auslassen oder als unbestätigt kennzeichnen. |
| Task-State und Freigabe | Hostgeführter Checkpoint mit eigener Revision; Freigabe und Seiteneffekte aus autoritativen Systemen prüfen. Eine Erinnerung darf keinen Checkpoint auf abgeschlossen setzen und keine Berechtigung erteilen. |

**Testorakel für die anschließende Probe:** In einer SQLite-Fixture lesen zwei unabhängige Verbindungen Revision 1 derselben Aussage. Der erste Worker bestätigt Revision 2. Der spätere Vorschlag mit Erwartung Revision 1 muss null Zeilen ändern und sichtbar in einen Konflikt laufen. Zweiter Fall: Suchindex hält noch Revision 1, während Revision 2 widerrufen oder korrigiert wurde. Der Host darf die alte Aussage nicht in den Modellkontext übernehmen. Dritter Fall: Dieselbe ID ist in zwei künstlichen Scopes vorhanden; Abruf und Quellbeleg dürfen nur im zulässigen Scope erscheinen. Zähle Konflikte und alte/fremde Kontexttreffer separat. Das prüft Hostlogik, nicht Modellqualität oder produktive Mandantensicherheit. Versuchsfortsetzung: [#12](https://github.com/MaikHo/AI-KnowledgeBase/issues/12).

### SQLite-Probe: Revision und Scope unmittelbar vor Kontextaufbau

**Ausgeführt am 06.12.2026:** Zwei getrennte Python-Prozesse führten jeweils 6/6 Tests aus, pro Test mit neuer SQLite-Datei und zwei unabhängigen Verbindungen. Umgebung: Linux x86_64, Python 3.12.16, SQLite 3.53.1. Die Reihenfolge ist kontrolliert: Beide Verbindungen lesen Revision 1 ohne offenen Schreibvorgang; die erste bestätigt Revision 2, erst danach schreibt die zweite. Keine zufälligen Thread-Rennen, kein Modell und kein realer Suchindex.

| Fall | Kontrollbeobachtung | Host mit Regeln |
| --- | --- | --- |
| Verspäteter Schreibvorschlag | Ohne Versionsbedingung überschreibt der zweite Vorschlag die Korrektur. | 0 Zeilen geändert; Revision 2 mit der Korrektur bleibt erhalten. |
| Veraltete Suchprojektion | Ungeprüfte Index-Payload enthält alte Aussage. | Revision 1 ausgelassen; aktuelle Revision 2 liefert die korrigierte Aussage mit Beleg. |
| Widerruf | Der Test bietet veraltete **und** aktuelle Referenz an. | Beide fehlen im Kontext; weder alte noch aktuelle widerrufene Revision kann durch den Schreibpfad wieder aktiviert werden. |
| Gleiche ID in zwei Scopes | Ungeprüfte Trefferliste enthält einen fremden Text. | Je Abfrage nur Text und Beleg des vom Host ausgewählten Scopes. Alte und fremde Treffer bleiben getrennte Fehlerkategorien. |

**Reproduktion:** Vom Repository-Stamm: `python3 beispiele/memory-projektion-sqlite/test_memory_projection.py -v`. Die Probe enthält zwei absichtlich ungeschützte Kontrollpfade. Der Index liefert im regulären Pfad nur `(scope, key, revision)`; der Host liest Text und Beleg aus dem autoritativen Snapshot, nicht aus der Index-Payload. Beim Schreiben liefert das betroffene Zeilenergebnis den Konflikt, nicht der Modelltext. [SQLite-Transaktionen](https://www.sqlite.org/lang_transaction.html) und [Isolation](https://www.sqlite.org/isolation.html) sind Datenbankmechanismen; Scope, Revisionsvorgabe und Widerruf sind hier zusätzliche Anwendungsregeln.

**Grenze:** Der Host-Scope ist ein kontrollierter Parameter, kein getesteter Authentifizierungs- oder Mandantenmechanismus. Der SQLite-Snapshot ist der Messpunkt; ein Widerruf **nach** dem Snapshot und vor dem Senden eines Prompts ist damit nicht abgedeckt. Bei strengem Widerrufsvertrag muss die Anwendung die Ausgabegrenze gesondert absichern und testen. Kein Nachweis für dezentralen Index, Last, Modellqualität oder produktive Isolation.
