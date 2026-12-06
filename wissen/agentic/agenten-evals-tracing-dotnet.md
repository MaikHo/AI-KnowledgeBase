---
title: "Evals und Tracing für einen kleinen .NET-Agenten"
kind: guide
updated: 2026-12-06
tags: [dotnet, evaluation, tracing, tool-calling, tests, agentic]
---

# Evals und Tracing für einen kleinen .NET-Agenten

**Status:** Der deterministische Host-Vorabtest ist ausgeführt. Kombinierte Persistenzfälle und echte Modellprofile bleiben geplant; kein Ranking. [Frühere echte Modellversuche](tool-calling-kleine-modelle.md) zeigen bereits, warum ein beobachteter Tool Call nicht mit einem korrekten, persistierten Ergebnis gleichzusetzen ist. Dieser Plan macht die Unterschiede für einen Zweimodellvergleich messbar.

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

## Ausgeführter Host-Vorabtest: ein Werkzeugvorschlag ist kein Auftrag

Das [C#-Labor](../../beispiele/tool-vertrag-net/Program.cs) ersetzt das Modell durch einen deterministischen Adapter. Der Host akzeptiert in der Recherchephase nur `notiz_lesen`, in der Commit-Phase nur `marker_setzen`. Die Tests prüfen gegen die **serverseitige** Positivliste, auch wenn der Fake einen dort nicht angebotenen Vorschlag erzeugt. Isolation durch eines dieser beiden Modellprofile wurde noch nicht gemessen.

**Fakten und Versuchsbedingungen:** Linux x64, .NET SDK 10.0.404, Release-Build mit Warnungen als Fehler: 0 Warnungen, 0 Fehler. Keine externen Pakete, kein Modell, kein Netzwerkzugriff im Testprogramm. Rein synthetische Eingaben, frischer Recording-Adapter je Fall; zwei getrennte Programmstarts mit identischer Konsolenausgabe. Pro Fall wurden die Entscheidung, die gezählten Zielaufrufe und das beobachtete Trace-Ereignis unabhängig abgeglichen.

| Prüfgruppe | Fälle | Beobachtung |
|---|---:|---|
| Werkzeugwahl und Existenz | 5 | Erlaubtes Lesen, kein Vorschlag, unbekannte Notiz, unbekanntes Werkzeug und Schreibvorschlag in Recherche. Kein Markereffekt. |
| Parser und Eingabegrenze | 8 | Doppelte Eigenschaft, Zusatzfeld `approved`, abweichende Großschreibung, fehlende Revision, String statt Integer, Null-ID, unvollständiges Fragment und 512-Byte-Grenze. Kein Markereffekt. |
| Autorisierung, Revision, erlaubter Effekt | 3 | Ohne Host-Freigabe bzw. bei falscher Revision null Zielaufrufe. Gültiger freigegebener Fall genau ein Zielaufruf. |

**Ergebnis: 16/16 in beiden Läufen.** Für denselben Payload mit zwei `revision`-Feldern (6, danach 7) lieferte `JsonSerializerOptions.Web` die Revision 7. Mit `new JsonSerializerOptions(JsonSerializerOptions.Strict) { MaxDepth = 4 }` wurde die Eingabe abgelehnt. Die Freigabe stammt nur aus der Test-Fixture. Die Trace-Tags enthalten feste Entscheidungslabels und keine Argumente.

**Einordnung:** Ein Tool-Schema hilft dem Modell, eine passende Form zu erzeugen. Die auszuführende Aktion entscheidet der Host anhand von Phase, DTO, fachlicher ID, Freigabe und frischer Revision. Das Strict-Preset ersetzt keinen JSON-Schema-Validator und keine fachliche Autorisierung. Es prüft insbesondere keine Ressourcenrechte, keinen Gültigkeitsbereich einer Freigabe und keine Seiteneffekt-Idempotenz. Die 512 Bytes begrenzen nur den bereits vorliegenden String; ein echter Streaming-Adapter muss die Summe während der Annahme der Fragmente begrenzen und erst einen vollständig abgeschlossenen Vorschlag weitergeben. Rohes JSON oder Artefakte nicht in Betriebs-Traces speichern.

**Grenze und nächster Schritt:** Der Marker ist ein Zähler im Speicher, kein Dateischreib- oder Neustartnachweis. Das Labor prüft auch weder Provider-Schemas noch SSE-Assembly, parallele Aufrufe, Retry-Reihenfolge oder reale Modellgüte. Als Nächstes dieselben Fälle an den persistenten [Freigabe-Store](freigaben-einmalig-dotnet.md) anschließen und bei falscher Revision und doppelter Operations-ID den tatsächlich zurückgelesenen Zustand belegen. Erst danach zwei echte Profile vergleichen.

**Reproduzieren:** `dotnet build beispiele/tool-vertrag-net/ToolVertrag.csproj -c Release -warnaserror` und `dotnet run --project beispiele/tool-vertrag-net/ToolVertrag.csproj -c Release --no-build`. Die Fixture und der Code stehen unter der Repository-Lizenz.

**Handbuchbezug:** [Kap. 6.1 Function Calling](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/01_Function_Calling.md) trennt syntaktisch gültige von zulässigen Vorschlägen. [Kap. 6.6 Berechtigungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/06_Berechtigungen.md) erklärt, warum sich Tool-Sichtbarkeit und Ausführungsberechtigung nicht gegenseitig ersetzen. Das Labor konkretisiert diese Grenzen, ohne einen Fehler im Handbuch nachzuweisen.

## Primärquellen

- [Microsoft: System.Text.Json in .NET 10, Duplicate Properties und Strict-Preset](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10/libraries#strict-json-serialization-options).
- [Microsoft: Distributed Tracing in .NET](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-instrumentation-walkthroughs).
- [OpenTelemetry GenAI Semantic Conventions](https://github.com/open-telemetry/semantic-conventions-genai): Referenz separat versionieren, statt die eigenen Test-Span-Namen für einen Standard zu halten.
- [Microsoft.Extensions.AI.Evaluation](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries) und [Agent Framework: Observability](https://learn.microsoft.com/en-us/agent-framework/agents/observability/).
