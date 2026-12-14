---
title: "ONNX Runtime in .NET: Ausgeführten Execution Provider nachweisen"
kind: guide
updated: 2026-12-14
tags: [dotnet, onnx, inference, testing]
description: "Warum eine erfolgreich gestartete GPU-Session noch keine GPU-Ausführung belegt und welche Abnahmen das unterscheiden."
---

# ONNX Runtime in .NET: Ausgeführten Execution Provider nachweisen

**Prüfstand 09.12.2026:** [ONNX Runtime v1.32.0](https://github.com/microsoft/onnxruntime/releases/tag/v1.32.0), Commit `fab30a46491a`. [MIT für den Bibliothekscode](https://github.com/microsoft/onnxruntime/blob/fab30a46491a40f5e4c968b80e8a59acbbb91b53/LICENSE). Native Provider-Pakete, Treiber und mitgelieferte Drittkomponenten separat prüfen. Quellcode geprüft; keine GPU-Ausführung und keine Latenz gemessen.

## Ein erfolgreicher Run kann auf zwei Providern rechnen

**Fakt:** ONNX Runtime weist nicht unterstützte Knoten standardmäßig dem CPU Execution Provider (EP) zu, wenn die explizit konfigurierten EPs sie nicht übernehmen. Ein korrektes Ergebnis bei vorhandenem GPU-Provider ist damit kein Beweis, dass der Graph vollständig auf dem gewünschten Provider lief. Für den geprüften vollständigen Runtime-Build setzt `session.disable_cpu_ep_fallback=1` eine strengere Session-Zusage: Die Initialisierung scheitert, wenn dem CPU EP Knoten zugeordnet sind. Explizit CPU hinzufügen **und** Fallback deaktivieren ist ein Konfigurationsfehler. [Konfigurationsvertrag](https://github.com/microsoft/onnxruntime/blob/fab30a46491a40f5e4c968b80e8a59acbbb91b53/include/onnxruntime/core/session/onnxruntime_session_options_config_keys.h#L392-L405), [Prüfung bei der Initialisierung](https://github.com/microsoft/onnxruntime/blob/fab30a46491a40f5e4c968b80e8a59acbbb91b53/onnxruntime/core/session/inference_session.cc#L3291-L3312).

**Einordnung:** Das ist eine Kontrolle der Graphzuordnung auf EP-Ebene, kein Nachweis für null CPU-Arbeit, null Datentransfers oder beschleunigte End-to-End-Latenz. Wer mehrere Nicht-CPU-EPs zulässt, muss zusätzlich nachweisen, welcher EP tatsächlich gewählt wurde. Die Fallback-Regel hier betrifft lokale Graphknoten. Sie ist nicht dasselbe wie die Auswahl eines anderen Modellservers im [Handbuchkapitel Modell-Routing](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/02_Modell-Routing.md#routing-nach-f%C3%A4higkeiten-und-datenklassen); das [Ollama-Beispiel](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/ollama-chat.sh#L3-L5) zeigt einen festen lokalen Endpunkt, nicht dessen Hardwarebelegung.

## Zwei Nachweise statt eines Häkchens

1. **Zuordnung und Effekt.** Eine echte Inferenz mit synthetischen Testdaten profilieren. Im gepinnten Executor trägt der Knotenevent `args.provider` aus der Kerneldefinition; die `_kernel_time`-Events belegen die dabei beobachtete Ausführung aus Sicht von ONNX Runtime. Keine oder unlesbare Events sind **kein Nachweis**. Optimierte Graphen können Knoten zusammenfassen: nicht die Knotenzahl aus dem Export als Laufzeit-Sollzahl verwenden. Providerinterne Hardware-Ausführung oder Kopierkosten bei Bedarf separat messen. [Executor](https://github.com/microsoft/onnxruntime/blob/fab30a46491a40f5e4c968b80e8a59acbbb91b53/onnxruntime/core/framework/sequential_executor.cc#L411-L470)
2. **Ergebnis und Leistung.** Für denselben Modell-Hash und Eingabetensor CPU-Baseline und Zielprovider gegen vorab festgelegte Toleranzen prüfen. Eine fachliche Schwelle als eigene Assertion behandeln: Ein zulässiger Score-Unterschied kann trotzdem die Entscheidung kippen. Warm-up, Startzeit und p50/p95 getrennt erfassen. Für die Latenzreihe Profiling abschalten und dieselbe Konfiguration erneut verwenden. [ML.NET-/ONNX-Schwellenprobe](mlnet-klassifikation.md#folgeprobe-geringe-score-abweichung-kann-die-fachentscheidung-kippen)

Parameter für eine C#-Prüfsession, keine vollständige Anwendung: Ziel-EP vorher über die für Paket und Plattform passende API explizit hinzufügen, CPU nicht hinzufügen. Den Prefix **vor** Aktivierung des Profilings setzen; der Setter reicht ihn zu diesem Zeitpunkt an native ORT weiter. Nach dem Sentinel-Run liefert `InferenceSession.EndProfiling()` den Profilpfad. [SessionOptions](https://github.com/microsoft/onnxruntime/blob/fab30a46491a40f5e4c968b80e8a59acbbb91b53/csharp/src/Microsoft.ML.OnnxRuntime/SessionOptions.shared.cs#L852-L880), [EndProfiling](https://github.com/microsoft/onnxruntime/blob/fab30a46491a40f5e4c968b80e8a59acbbb91b53/csharp/src/Microsoft.ML.OnnxRuntime/InferenceSession.shared.cs#L904-L915).

```csharp
options.AddSessionConfigEntry("session.disable_cpu_ep_fallback", "1");
options.ProfileOutputPathPrefix = diagnosticPrefix;
options.EnableProfiling = true;
```

## Offline optimierte Modellartefakte separat abnehmen

**Quellenprüfung vom 14.12.2026:** Die ONNX-Runtime-Dokumentation unterscheidet Optimierung beim Start der Session vom Speichern eines bereits optimierten Graphen. Beim Offline-Export können die gewählten Execution Provider und das Ziellayout den gespeicherten Graphen beeinflussen. Bei v1.32.0 warnt der Code beim Speichern oberhalb von `ORT_ENABLE_EXTENDED` mit aktiviertem `NchwcTransformer` ausdrücklich vor hardwarespezifischen Optimierungen. Das Ausbleiben dieser einzelnen Warnung ist kein Portabilitätsnachweis. [Optimierungsdokumentation](https://onnxruntime.ai/docs/performance/model-optimizations/graph-optimizations.html#onlineoffline-mode), [versionierter Quellcode](https://github.com/microsoft/onnxruntime/blob/fab30a46491a40f5e4c968b80e8a59acbbb91b53/onnxruntime/core/session/inference_session.cc#L3357-L3374).

**Folge für die Abnahme:** Den Hash des ursprünglichen Exports und den Hash des offline optimierten Artefakts getrennt protokollieren. Für jedes Zielprofil denselben synthetischen Input zuerst mit dem ursprünglichen Export, dann mit dem dort vorgesehenen optimierten Artefakt ausführen. Session-Start, beobachtete Provider im Profil und fachliche Ergebnisparität getrennt prüfen. Ein früherer Erfolgsnachweis auf einem anderen Zielprofil ersetzt diesen Test nicht. Hier wurde weder ein optimiertes Modell erzeugt noch ein Zielgerät getestet.

## Kleinster geplanter Nachweis pro Zielkonfiguration

| Fall | Abnahmekriterium |
|---|---|
| CPU-Referenz und dokumentierter Ziel-EP, identischer kleiner Graph | Beide liefern die erwarteten Ergebnisse. Zielsession mit strenger Option initialisiert; Profil enthält erwartete EP-Kernel statt eines leeren Profils. |
| Bewusst validierter Gegenfall: ein auf der gewählten EP-/Versions-Kombination nicht übernommener Rechenknoten | Ohne strenge Option muss der Kontrolllauf tatsächliche CPU-Zuordnung zeigen, sofern CPU den Knoten unterstützt. Mit strenger Option muss die Initialisierung genau wegen CPU-Zuordnung scheitern, nicht wegen fehlender Treiber. |
| Reales Modell je RID/EP, feste und erlaubte dynamische Eingaben | Ergebnisparität und Fachentscheidung je Eingabe prüfen. Falls CPU-Knoten explizit zugelassen werden, Hybridprofil benennen und erneut nach Laufzeit, Speicher und Korrektheit abnehmen. |

Bei der Abnahme mitloggen: Modell-Hash und Opset, Runtime-/Treiber- und Paketversion, RID, Gerät, konfigurierte und beobachtete EPs, Optimierungsstufe, Eingabeformen und Toleranzen. Ein CPU-only Host ersetzt keinen Zielgerätetest. Für Bildmodelle zusätzlich den [Pixel-zu-Tensor-Vertrag](timm-onnx-bildvorverarbeitung.md) separat prüfen.
