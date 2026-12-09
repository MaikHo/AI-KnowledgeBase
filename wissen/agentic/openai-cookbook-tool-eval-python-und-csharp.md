---
title: "OpenAI Cookbook: Ein Tool-Eval, zwei Implementierungen in Python und C#"
kind: guide
updated: 2026-12-09
tags: [openai, cookbook, evaluation, tool-calling, python, dotnet]
---

# OpenAI Cookbook: Ein Tool-Eval, zwei Implementierungen in Python und C#

Aus dem OpenAI Cookbook lohnt sich für lokale Agenten besonders **deterministische Zuordnung der erwarteten und beobachteten Toolaufrufe**. Dieselbe JSON-Fixture läuft hier in Python und C#. Kein Anbieter-SDK, Modell, API-Key, OpenAI-Konto oder LLM-Judge nötig.

## Was aus dem Cookbook übernommen wurde

Quellenreview am 09.12.2026 auf Commit `b95ea38718e4`; Repository [MIT](https://github.com/openai/openai-cookbook/blob/b95ea38718e42c0ebe69c52811f0920a94f2913d/LICENSE). Das [Duplex-Voice-Eval](https://github.com/openai/openai-cookbook/blob/b95ea38718e42c0ebe69c52811f0920a94f2913d/examples/audio/duplex_voice_agent_evaluation/README.md#5-results-and-metrics) berichtet Task-, Audio- und Ressourcenmetriken getrennt. Relevant sind hier die [rekursive Argument-Teilmenge und maximale Eins-zu-eins-Zuordnung](https://github.com/openai/openai-cookbook/blob/b95ea38718e42c0ebe69c52811f0920a94f2913d/examples/audio/duplex_voice_agent_evaluation/shared/grading/matching.py#L16-L59) und die [separate Auswertung verbotener Toolaufrufe](https://github.com/openai/openai-cookbook/blob/b95ea38718e42c0ebe69c52811f0920a94f2913d/examples/audio/duplex_voice_agent_evaluation/run_harness/graders.py#L408-L451). Die Live-Pfade und ihre Dienste sind nicht Teil des lokalen Beispiels; laut [Cookbook](https://github.com/openai/openai-cookbook/blob/b95ea38718e42c0ebe69c52811f0920a94f2913d/examples/audio/duplex_voice_agent_evaluation/README.md#2-configure-your-environment) bedeutet `--no-judge` nicht automatisch, dass keine anderen Modellaufrufe stattfinden.

**Warum Zuordnung statt „irgendein Treffer“?** Man erwarte zwei Leseaufrufe: einmal beliebiger Scope, einmal ausdrücklich `alpha`. Beobachtet wurden erst `alpha`, dann `beta`. Eine gierige Zuordnung kann `alpha` für die allgemeine Erwartung verbrauchen und fälschlich nur 1/2 melden. Eine maximale Eins-zu-eins-Zuordnung ordnet `beta` der allgemeinen und `alpha` der speziellen Erwartung zu. Fehlt der zweite reale Aufruf, darf derselbe `alpha`-Aufruf nicht zweimal zählen.

## Reproduzierbarer Minimalversuch

[Fixture und beide Implementierungen](../../beispiele/cookbook-tool-eval/README.md). [Python](../../beispiele/cookbook-tool-eval/grade.py) nutzt die Standardbibliothek; [C#](../../beispiele/cookbook-tool-eval/Program.cs) nutzt `System.Text.Json` und wird in .NET 10 ohne externe NuGet-Pakete gebaut. Beide prüfen exakt dieselben [neun Fälle](../../beispiele/cookbook-tool-eval/cases.json), einschließlich Mehrdeutigkeit, fehlendem/zusätzlichem Aufruf, Fehler, Untätigkeit, falschem Argument und verbotenem Versuch.

**Tatsächlich ausgeführt:** Linux x86_64, Python 3.12.16, .NET SDK 10.0.404; 9/9 Fälle je Sprache, Ausgabe bytegleich. Release-Build mit 0 Warnungen und 0 Fehlern, Restore aus leerer lokaler Quelle. Auch der doppelt projizierte Aufruf zählt nicht als Nachweis eines zweiten Aufrufs. Kein fremdes Notebook, kein Modell, kein Audio und kein Live-Harness ausgeführt.

## Der Vergleich ist ein Gate, kein Modellurteil

- **Zwei Ausgaben:** Zahl zugeordneter erfolgreicher Aufrufe / größere Zahl aus Erwartungen und beobachteten Zeilen, daneben ein separates hartes Gate. Bei 0/0 keinen Quotienten erfinden: Die absichtlich leere Spur kann fachlich richtig sein.
- **Bewusste Abweichungen:** Das Minimalbeispiel vergleicht nur flache String-Argumente exakt. Es gleicht keine verschachtelten JSON-Strukturen ab, prüft keine Sequenz- oder Zeitregeln und behandelt jede unbekannte Tool-Art als unzulässigen Versuch, auch wenn sie abgewiesen wurde. Es wertet doppelte IDs in der Eingabespur als Datenqualitätsfehler. Das Cookbook kann dagegen [doppelte Terminal-Projektionen zusammenführen](https://github.com/openai/openai-cookbook/blob/b95ea38718e42c0ebe69c52811f0920a94f2913d/examples/audio/duplex_voice_agent_evaluation/shared/grading/scoring.py#L89-L106). Im echten System Duplikate desselben Logs und tatsächlich wiederholte Ausführungen über Quelle und Invocation-ID unterscheiden; abgewiesene Versuche und unerlaubte Effekte separat zählen.
- **Keine Erfolgsfiktion:** Ein synthetisches Tool-`completed` beweist keinen externen Zielzustand. Für schreibende Aktionen einen unabhängigen Readback, persistente Nachweise und überprüfte Freigaben hinzufügen. [OpenAI Function Calling](https://developers.openai.com/api/docs/guides/function-calling) trennt Modellaufruf und tatsächliche Ausführung; die [Eval-Leitlinien](https://developers.openai.com/api/docs/guides/evaluation-best-practices) unterscheiden Tool-Auswahl und Argumente. Strikte Formvalidierung ersetzt beides nicht.

Praktischer Einstieg: Dieses Gate **vor** jeden Modellvergleich setzen. Danach denselben Fällen Aufzeichnungen aus einem Python- oder C#-Adapter zuführen, Modell und Berechtigungen gleich halten und fachlichen Effekt, Latenz und Abweichungen getrennt berichten. Siehe [vorhandenen .NET-Eval-Plan](agenten-evals-tracing-dotnet.md) und [Handbuch 11.5: Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md).
