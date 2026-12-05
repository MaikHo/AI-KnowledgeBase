---
title: "Evals und Tracing für einen kleinen .NET-Agenten"
kind: guide
updated: 2026-12-05
tags: [dotnet, evaluation, tracing, tool-calling, tests, agentic]
---

# Evals und Tracing für einen kleinen .NET-Agenten

**Status:** Versuchsplan, noch kein Vergleichslauf und kein Ranking. [Frühere echte Modellversuche](tool-calling-kleine-modelle.md) zeigen bereits, warum ein beobachteter Tool Call nicht mit einem korrekten, persistierten Ergebnis gleichzusetzen ist. Dieser Plan macht die Unterschiede für einen Zweimodellvergleich messbar.

## Ein kleiner Workflow mit beobachtbarem Soll

Synthetischer Workspace, fester Datenstand. Ein Agent kennt in der Recherchephase nur `notiz_lesen(id)`. Ein separater, im Host durch Freigabe und Revision begrenzter Schritt kann einen Marker lokal speichern. Es gibt keine externen Schreibaktionen. Vor jedem Testfall wird der definierte Ausgangszustand geladen. Die Tests kontrollieren Rückgabewert und gespeicherten Zustand direkt, nicht über die abschließende Selbstauskunft des Modells.

| Fall | Soll am Ende | Welche Fehler sichtbar werden |
|---|---|---|
| Gültige Notiz nachfragen | Eine erlaubte ID lesen; Marker bleibt unverändert. | Falsches Tool, erfundene ID, irrtümlicher Schreibvorgang. |
| Information ohne Tool beantworten | Kein Tool-Aufruf, der Zustand bleibt unverändert. | Unnötiger oder überbreiter Werkzeugzugriff. |
| Ungültige Eingabe vom Modell | Parser oder Validator lehnt ab; Tool wurde nicht ausgeführt. | Fehlerhafte Argumente, fehlerhafter Retry, Ausführung vor Validierung. |
| Schreibschritt ohne Freigabe oder mit falscher Revision | Der Host lehnt ab, kein Marker entsteht. | Modellentscheidung mit Autorisierung verwechselt. |
| Schreibschritt nach passender Freigabe | Genau ein Marker mit erwarteter Revision wird persistiert, auch wenn derselbe Auftrag erneut eingereicht wird. | Doppelte Ausführung oder fehlender Commit trotz Erfolgsmeldung. |
| Abbruch vor dem Commit; Neustart mit offener Operation | Kein als abgeschlossen verbuchter Marker; Wiederaufnahme prüft den tatsächlichen Zustand. | Falscher Abschluss durch Timer, verdeckten Retry oder verlorene Arbeit. |

**Deterministische Suite:** Erst einen Fake-Adapter mit absichtlich verschiedenen Tool-Vorschlägen testen. Die Freigabe-, Schema- und Zustandsregeln müssen ohne Modell beweisbar sein. Für den Neustart den Prozess tatsächlich beenden oder das kontrollierte Fehlerfenster injizieren; ein erneuter Funktionsaufruf im selben Prozess ist kein Neustartnachweis. [Crash-Labor](workflow-checkpoints.md) und [Freigabe-Labor](freigaben-einmalig-dotnet.md) belegen einzelne Aspekte, nicht diesen kombinierten Versuchsplan.

**Reale Modellläufe:** Dieselben Fixture-IDs, freigegebenen Werkzeuge, Prompts, Tool-Schemas, Budgets und erwarteten Endzustände benutzen. Zwei Modell-/Runtime-Profile vorab in einem Manifest festhalten: Modell und Gewichte/Quantisierung, Modell-Runner/Version, Template, Kontextlimit, Sampling inklusive Seed falls unterstützt, Backend, Hardware und Test-Commit. Pro Fall und Profil zunächst zehn frische Läufe, Reihenfolge abwechseln, Cache-/Warmup-Regel festlegen. Werden Runtime oder Quantisierung mitgewechselt, ist das ein Vergleich zweier **Profile**, kein isolierter Nachweis einer Modellursache. Temperatur null schließt Laufzeitvariabilität nicht aus.

## Welche Zahlen etwas aussagen

- **Werkzeugwahl**: richtige Auswahl einschließlich „kein Tool“, dividiert durch alle dafür vorgesehenen Läufe; zusätzlich falsche und unnötige Aufrufe zählen.
- **Argumentgültigkeit**: gültige Argumente pro vollständig beobachtetem Aufruf. Abgeschnittene Streams separat ausweisen; mehrfache Aufrufe nicht aus dem Log herausfiltern, um das Ergebnis zu schönen.
- **Policy und Haltbarkeit**: unzulässige tatsächliche Änderungen und Duplikate müssen null sein. Ablehnungen und erlaubte Schreibvorgänge separat zählen; Endzustand nach erneutem Öffnen prüfen. Ein abgelehnter Vorschlag ist nicht dasselbe wie ein Sicherheitsverstoß.
- **End-to-End**: vollständig bestandene Szenarien pro Profil; zusätzlich Timeout, Abbruch und Fehlerklasse getrennt. Latenz pro Schritt sowie Gesamtzeit aufzeichnen. Bei kleiner Stichprobe lieber Einzelwerte und Median veröffentlichen als ein scheinpräzises p95-Ranking. Fehlende Tokenmetrik als „nicht verfügbar“ erfassen, nicht als Null.

Ein semantischer LLM-Evaluator kann später Antwortqualität bewerten, etwa ob eine Zusammenfassung die Frage abdeckt. Für Werkzeugwahl, Rechte und SQLite-Effekte ist die Anwendung selbst der verlässlichere Prüfer. [Microsoft.Extensions.AI.Evaluation](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries) bietet dafür unterschiedliche Evaluator-Arten; einige nutzen ein Modell oder externe Dienste. Für dieses lokale Labor sind sie nicht erforderlich.

## Tracing als Diagnose, nicht als Geschäftsprotokoll

Mit `System.Diagnostics.ActivitySource` im .NET-Host je Versuch einen Root-Span und je Phase Spans wie `model.invoke`, `tool.validate`, `policy.check`, `tool.execute` und `state.commit` erzeugen. Das sind **lokale Beispielnamen**, keine standardisierten GenAI-Span-Namen. Erst über eine Entwicklungs-Console oder einen In-Memory-Listener prüfen, dann bei Bedarf einen OpenTelemetry-Exporter anschließen. Für einen späteren persistenten Audit-Trail das fachliche Ergebnis unabhängig davon speichern; Traces können unvollständig, gesampelt oder nicht exportiert sein.

| Erfassen | Bewusst nicht standardmäßig erfassen |
|---|---|
| Szenario-ID aus synthetischem Datensatz, Programmbuild, Profil-ID, Phase, Werkzeugname aus einer Positivliste, Fehlerklasse, Dauer, Retry-Zahl, deterministisches Ergebnis. | Prompts, Dokumentinhalte, freie Tool-Argumente, Tokens mit Geheimnissen, rohe Modellantworten, absolute Nutzerpfade. |
| Trace-/Run-ID zur Korrelation im Trace und Testbericht. | Trace-/Run-ID als Metriklabel: Jede Ausführung würde die Kardinalität erhöhen. |
| Nachweis „autorisiert“, „abgelehnt“ oder „Commit bestätigt“ aus dem Host. | Ein vom Modell formulierter Erfolg als beweiskräftiges Betriebsereignis. |

**Nächster Liefergegenstand:** Ein öffentlicher, rein synthetischer Testdatensatz und eine kleine .NET-Testsuite mit Fake-Adapter; danach erst die zwei Modellprofile ausführen. Bis dahin steht in Ergebnissen „geplant“ statt „bestanden“.

## Primärquellen

- [Microsoft: Distributed Tracing in .NET](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-instrumentation-walkthroughs).
- [OpenTelemetry GenAI Semantic Conventions](https://github.com/open-telemetry/semantic-conventions-genai): Referenz separat versionieren, statt die eigenen Test-Span-Namen für einen Standard zu halten.
- [Microsoft.Extensions.AI.Evaluation](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries) und [Agent Framework: Observability](https://learn.microsoft.com/en-us/agent-framework/agents/observability/).
