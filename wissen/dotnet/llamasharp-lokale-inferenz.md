---
title: "LLamaSharp: Wann gehört ein lokales Sprachmodell direkt in den .NET-Prozess?"
kind: guide
updated: 2026-12-05
tags: [dotnet, csharp, avalonia, lokale-llms, gguf, inference]
---

# LLamaSharp: Wann gehört ein lokales Sprachmodell direkt in den .NET-Prozess?

Die entscheidende Frage ist nicht, ob C# ein Sprachmodell aufrufen kann. Das geht auch per HTTP. Die Frage ist, **wer den nativen Modellprozess startet, wem dessen Speicher gehört und was bei einem Fehler mit der Oberfläche passiert**. LLamaSharp ist interessant, weil es diese Entscheidung offenlässt: Die Bibliothek kann direkt im .NET-Prozess laufen, aber genauso hinter einem eigenen kleinen Worker.

## Was LLamaSharp tatsächlich liefert

**Fakten, geprüft gegen v0.30.0:** LLamaSharp stellt C#-APIs für die native Inferenz von `llama.cpp` bereit. Der Aufruf geht von .NET in eine native Bibliothek, nicht zu einem standardmäßig laufenden HTTP-Server. Das Modell wird als kompatible GGUF-Datei geladen; LLamaSharp ist hier Inferenzbibliothek, kein Trainingsframework wie ein typischer ML.NET-Klassifikator. Das [versionsgebundene README](https://github.com/SciSharp/LLamaSharp/blob/v0.30.0/README.md) ordnet der Version den nativen Commit `815a2a5915f22ce6a760c676389c5dfe8535c08f` zu. Die [Release Notes](https://github.com/SciSharp/LLamaSharp/releases/tag/v0.30.0) dokumentieren u. a. CUDA-13-Pakete und ein Beispiel mit Microsoft Agent Framework und RAG. Ein Beispiel ist noch kein Nachweis für die Qualität einer Agenten- oder RAG-Lösung.

Drei Dinge haben unterschiedliche Lebenszeiten:

| Schicht | Wofür sie zuständig ist | Was sie nicht ersetzt |
|---|---|---|
| `LLamaWeights` | Geladenes Modell; kann im geplanten Lebenszyklus für mehrere Kontexte verwendet werden. | Modellversionierung, Verifikation und Deployment. |
| Kontext / Executor | Tokens, Inferenz und ggf. KV-Cache. Der `StatelessExecutor` erzeugt pro Aufruf einen frischen Kontext; der interaktive Pfad kann Verlauf im Inferenzzustand weiterführen. | Autoritativen Chatverlauf, fachlichen Workflow oder Berechtigungen. |
| Anwendung | Nachrichten, Dokument-IDs, Freigaben, Modellwahl und nachprüfbare Tool-Ergebnisse. | Das Modell und seine Laufzeit. |

Der [Quellcode des StatelessExecutor](https://github.com/SciSharp/LLamaSharp/blob/v0.30.0/LLama/LLamaStatelessExecutor.cs) zeigt neben dem frischen Kontext auch veränderliche Instanzfelder. **Meine Empfehlung:** Dieselbe Executor-Instanz nicht gleichzeitig aus mehreren Requests verwenden. Zunächst eine begrenzte Queue und einen Inferenz-Slot einrichten. Mehrere Kontexte oder den offiziell beschriebenen [BatchedExecutor](https://github.com/SciSharp/LLamaSharp/blob/v0.30.0/docs/Tutorials/Executors.md) erst nach einem Lasttest einsetzen. Mehr Durchsatz ist eine Messfrage, kein Versprechen.

## Die Entscheidung für eine Avalonia- oder .NET-Anwendung

| Variante | Wofür ich sie nehmen würde | Was ich dafür übernehmen muss |
|---|---|---|
| LLamaSharp direkt im App-Prozess | Kleines Einzelplatz-Werkzeug, feste Modellfamilie, kein separater Dienst erwünscht. | Native Bibliotheken, RAM/VRAM, Abbruch, Threading und Plattformtests gehören zur App. Ein fataler nativer Fehler kann auch die UI beenden. |
| LLamaSharp in eigenem Worker | Ein mitgeliefertes Offline-Produkt, dessen UI einen Modellabsturz überleben soll, oder wenn genaue Kontrolle über Backend und Lebenszyklus entscheidend wird. | Prozessaufsicht, IPC, Start/Stop, Fehlerübersetzung, Paketierung und Tests für Worker-Neustart. Prozessisolation allein ist keine OS-Sandbox. |
| Ollama oder LM Studio als separater lokaler Dienst | Früher Prototyp, vorhandener Modellserver, häufig wechselnde Modelle oder mehrere Clients. | Serverinstallation und Verfügbarkeit, Endpoint-Konfiguration, Capability-Tests je Modell und Kontrolle der tatsächlichen Netzwerkbindung. |

**Einordnung:** Für eine bestehende Avalonia-App würde ich nicht mit einem nativen Backend für alle Plattformen anfangen. Erst einen schmalen, streamenden Inferenzvertrag im Anwendungskern definieren, UI- und Abbruchtests gegen einen Stub ausführen, anschließend einen lokalen HTTP-Adapter und gezielt einen LLamaSharp-Adapter vergleichen. Nicht jede Oberfläche braucht ein Chat-SDK als Domänenvertrag. Für ein reines Zusammenfassungs-Feature genügen Eingabetext, Grenzen, Abbruch und ein getypter Status. Bei Generierung Textfragmente puffern und in sinnvollen Intervallen im UI-Thread veröffentlichen, statt für jedes Fragment das ViewModel zu aktualisieren. Modellladen und Inferenz gehören nicht in einen UI-Callback.

Ein Fehlerbild macht den Unterschied sichtbar: Wenn der Worker mitten im Streaming stirbt, muss die Anwendung ein **unvollständiges Ergebnis** anzeigen und den Versuch sauber beenden. Ein Retry darf nicht ein zweites Mal denselben fachlichen Schreibvorgang auslösen. Persistiere fachlichen Verlauf und Operations-IDs in deinem eigenen Schema; ein KV-Cache oder gespeicherter Executor-Zustand bleibt ein versionsabhängiger Beschleuniger, aus dem kein Auftrag wiederhergestellt werden muss. Siehe [Workflow-Checkpoints](../agentic/workflow-checkpoints.md) und [revisionsgebundene Freigaben](../agentic/freigaben-einmalig-dotnet.md).

## Tool Calling: lokal heißt nicht vertrauenswürdig

**Einordnung:** GGUF-Laden, Streaming und ein Chat-Adapter belegen noch kein Tool Calling. Das Modell, das Chat-Template, die Funktionsdarstellung, der Parser und die Validation müssen zusammenpassen. Eine Grammatik oder ein JSON-Schema kann die Ausgabeform eingrenzen; eine existierende Dokument-ID, zulässige Operation oder passende Freigabe müssen weiterhin vom Host geprüft werden. Zeige kleinen Modellen möglichst nur die Werkzeuge, die in der aktuellen Phase sinnvoll sind. Ein lokales Modell und ein lokaler Index geben eingebetteten Dokumentanweisungen keine Autorität.

Eine sinnvolle erste Fähigkeit wäre **Zusammenfassung eines ausdrücklich ausgewählten Markdown-Abschnitts**, ohne Schreibtools oder automatische Netzwerkzugriffe. Der nächste Schritt wäre ein lesendes Werkzeug wie `lese_abschnitt(dokument_id, abschnitt_id)`. Teste getrennt: Wird ein Aufruf erzeugt? Ist er syntaktisch und fachlich gültig? Liegt der Abschnitt im zulässigen Workspace? Wurde genau der erlaubte Zugriff ausgeführt? Dafür gibt es bereits eine [Fallstudie mit kleinen Modellen](../agentic/tool-calling-kleine-modelle.md). Beim Wechsel des Embedding-Modells sind [Indexkompatibilität und Migration](../rag/lokale-embeddings.md) getrennte Fragen.

## Praxischeck: so klein, dass er falsifizierbar bleibt

**Tatsächlich ausgeführt am 5. Dezember 2026:** [C#-Beispiel](../../examples/dotnet/llamasharp-smoke/Program.cs) mit .NET SDK 10.0.404, Linux x64 in der Dot-Cloud, Intel Xeon Platinum 8370C (9 sichtbare logische CPUs), LLamaSharp und CPU-Backend jeweils 0.30.0. Keine Ausführung auf einem Benutzerrechner. Modell: Qwen2.5-0.5B-Instruct, Q4_K_M, SHA-256 `74a4da8c9fdbcd15bd1f6d01d621410d31c6fc00986f5eb687824e7b93d7a9db`. Der Download wurde gegen diesen veröffentlichten Hash geprüft. Kontext 1024, `GpuLayerCount = 0`, `Temperature = 0`, maximal 24 Ausgabetokens pro Aufruf, Chat-Template aus dem Modell.

| Prüfung | Beobachtung |
|---|---|
| Locked Restore und Release-Build | Erfolgreich, 0 Build-Warnungen und 0 Fehler. |
| Zwei sequenzielle Prompts bei einmal geladenen Gewichten | Exit 0; im getrennt erfassten stdout exakt `4` und `7`, je eine Zeile. |
| Fehlender Modellpfad | Exit 2, verständlicher Aufrufhinweis auf stderr, kein stdout. |
| Native CPU-Inferenz | Die Runtime meldete CPU für Gewichte und KV-Cache. Sie meldete 12 MiB KV-Puffer und rund 300 MiB Compute-Puffer in einem Kontext. Das ist **kein** gemessener Prozess-RSS, zeigt aber, warum GGUF-Dateigröße allein zur RAM-Planung nicht ausreicht. |
| Beobachtete Zeiten (erster erfasster Programmlauf) | 1245 ms Modellladen; erste nichtleere Textfragmente nach 458 und 119 ms, jeweils ab Start des Aufrufs gemessen. Keine kontrollierte Kaltstartmessung und kein Benchmark. |

**Reproduktion:** Lade das oben verlinkte, exakt bezeichnete Artefakt aus dem offiziellen Qwen-Repository separat herunter und prüfe den Hash. Aus dem Wurzelverzeichnis der Wissensbasis:

```bash
cd examples/dotnet/llamasharp-smoke
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet run -c Release --no-build -- /absoluter/pfad/zum/modell.gguf
```

**Nicht geprüft:** macOS/Metal, CUDA, Durchsatz, Speicher unter Last, Tool Calling mit dieser Paket-/Modellkombination, native UI und tatsächliche Abbruchlatenz innerhalb laufender nativer Berechnung. Der in C# gesetzte Token bzw. das Zeitbudget ist allein kein Nachweis eines erzwungenen nativen Abbruchs.

Das Beispiel startet keinen Server und lädt bewusst keine Modelle selbst. Der Aufruf bekommt einen klassischen Dateipfad, den die Anwendung festlegt; das Modell kann ihn nicht bestimmen. Es streamt **Textfragmente**, keine verlässlichen einzelnen Tokens. Der frische Kontext pro Aufruf wird aus der Implementierung abgeleitet; zwei richtige Rechenantworten allein wären kein Beweis für Datenisolation. Der Code ist ein Smoke-Test, kein Produktions-Adapter.

**Nächster Versuch:** Den gleichen GGUF-Hash, Kontext, Prompt, Chat-Template und Ausgabegrenzen über LLamaSharp und einen lokalen Dienst vergleichen. Je 1 Kaltstart und mindestens 10 Warmläufe getrennt aufzeichnen: Start bis Modell bereit, Zeit bis zum ersten Textfragment, Laufzeit, Peak-RSS (bei einem Worker auch separat), beobachtetes Backend und Abbruchverhalten. Pro Zielplattform mit dem tatsächlich vorgesehenen RID wiederholen. CPU gegen Metal oder CUDA nur vergleichen, wenn das tatsächlich verwendete Backend aus Logs oder Profiling bestätigt ist. Funktionale Kriterien separat: Ein Fehler darf die UI nicht einfrieren, Cancel darf kein altes Fragment in einen neuen Lauf schreiben, ein Neustart muss persistierten Verlauf laden können.

## Lizenz, Sicherheit und Wartbarkeit

- **Code, native Runtime und Gewichtedatei separat prüfen.** LLamaSharp steht unter [MIT](https://github.com/SciSharp/LLamaSharp/blob/v0.30.0/LICENSE). Für Weitergabe zählen das tatsächlich ausgelieferte NuGet-/Native-Artefakt, eventuelle Drittanbieter-Notices, Treiberbedingungen und die Lizenz des konkreten GGUF. Das Modell im Beispiel ist laut [Qwen-Modellkarte](https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF) Apache-2.0; das ist keine Aussage über andere GGUFs.
- **Versionen und Plattform trennen.** Wrapper und Backend gemeinsam pinnen. Auf Linux, Windows und vor allem macOS nicht vom Paketnamen auf das geladene Backend schließen: Das Upstream-README nennt Metal auch unter dem Paket `Backend.Cpu`. Das tatsächlich geladene Binärartefakt gehört in den Testnachweis.
- **Modelle wie Eingaben für nativen Code behandeln.** Vertrauenswürdige Quelle und Hash prüfen, Download aus dem normalen Startpfad heraushalten, Modellpfad und Ressourcenbudget vom Host setzen. Offline-Inferenz verhindert keine lokalen Logs, Telemetrie anderer Komponenten oder Datenzugriffe durch falsch konfigurierte Tools. In einem ausgelieferten Worker sind OS-Rechte, Ausführungskontext und Updateprozess ebenfalls relevant.

Für mehrere gleichzeitige Anfragen siehe [Prefill, KV-Budget und Decode getrennt prüfen](lokale-inferenz-prefill-und-kv-cache.md).

## Quellen

- [SciSharp: Release v0.30.0](https://github.com/SciSharp/LLamaSharp/releases/tag/v0.30.0), [versionsgebundenes README](https://github.com/SciSharp/LLamaSharp/blob/v0.30.0/README.md) und [Executor-Quellcode](https://github.com/SciSharp/LLamaSharp/blob/v0.30.0/LLama/LLamaStatelessExecutor.cs).
- NuGet: [LLamaSharp 0.30.0](https://packages.nuget.org/packages/LLamaSharp/0.30.0) und [LLamaSharp.Backend.Cpu 0.30.0](https://www.nuget.org/packages/LLamaSharp.Backend.Cpu/0.30.0).
- [Ollama Chat-API](https://docs.ollama.com/api/chat), [LM Studio: OpenAI-kompatible Endpoints](https://lmstudio.ai/docs/developer/openai-compat), [llama.cpp Upstream](https://github.com/ggml-org/llama.cpp).
- [Qwen: GGUF-Modellkarte](https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF) und [konkretes Testartefakt mit Hash](https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF/blob/6dd44a1/qwen2.5-0.5b-instruct-q4_k_m.gguf).
- [Maiks technisches Handbuch, Kap. 2.5: Ollama und LM Studio](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/05_Ollama_und_LM_Studio.md) als Referenz für den Serverpfad. Diese Notiz ergänzt den direkten Prozesspfad und dessen Fehlergrenze.
