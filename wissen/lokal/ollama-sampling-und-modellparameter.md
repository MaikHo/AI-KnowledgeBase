---
title: "Ollama-Sampling: Temperatur, Top-p und Seed gezielt vergleichen"
kind: guide
updated: 2026-12-11
tags: [ollama, sampling, inference, evaluation, dotnet, python]
description: "Modellparameter von Kontext- und Laufbudgets trennen und mit denselben Prüffällen bewerten."
---

# Ollama-Sampling: Temperatur, Top-p und Seed gezielt vergleichen

Wenn eine KI denselben Auftrag anders beantwortet, muss das nicht am Kontextfenster liegen. Sampling entscheidet, welche Fortsetzung das Modell aus seinen Kandidaten wählt. Die Kontextgröße bestimmt, wie viel Eingabe und Verlauf in den Modellaufruf passen. Das Auftragsbudget begrenzt, wie viel Arbeit der Agent insgesamt starten darf. Diese drei Dinge sollte man nicht mit einem einzigen Regler zu lösen versuchen.

## Was die Regler steuern

| Option | Wirkung | Was sie nicht zusichert |
| --- | --- | --- |
| `temperature` | Ändert, wie stark wahrscheinliche gegenüber weniger wahrscheinlichen Fortsetzungen bevorzugt werden. | Korrekte Fakten, passende Werkzeuge oder eine stabile Anwendung über Runtime-Wechsel. |
| `top_p` | Begrenzt Sampling auf einen Kandidatenbereich nach aufsummierter Wahrscheinlichkeit. Weitere Sampler wie Top-k können mitwirken. | Eine bestimmte Anzahl verbleibender Kandidaten oder einen garantierten Qualitätsgewinn. |
| `seed` | Legt den Startwert für Zufallsauswahl fest. Ein fixer Wert hilft, ein Experiment bei gleichem Setup zu wiederholen. | Identische Ergebnisse zwischen anderen Modellrevisionen, Backends, Sampler-Konfigurationen oder unterschiedlich zusammengesetzten Prompts. |
| `num_ctx` / `num_predict` | Kontextfenster bzw. Maximum für die Generierung laut Modelfile-Vertrag. | Begrenzung aller Aufrufe, Tool-Laufzeiten oder Wiederholungen eines Agentenauftrags. |

Quellen, geprüft 11.12.2026: [Ollama Modelfile, gültige Parameter](https://docs.ollama.com/modelfile#valid-parameters-and-values) · [Ollama Chat-API](https://docs.ollama.com/api/chat). Die Tabellenwerte unten sind Testprofile, keine Defaults oder Empfehlungen für jedes Modell. [Request-, Run- und Maschinenbudgets](../agentic/kontext-und-run-budgets.md) müssen getrennt begrenzt werden.

## Gleiche Wire-Optionen in C# und Python

Die Optionen gehören bei der dokumentierten lokalen Chat-API in das Feld `options`. Dieses Beispiel zeigt nur die Nutzlast für einen ansonsten gleich aufgebauten Auftrag, nicht die Auswahl eines SDKs oder ein funktionierendes Produktionsprofil.

C# (`options` wird mit dem Request serialisiert):

```csharp
var options = new { temperature = 0.2, top_p = 0.9, seed = 42, num_predict = 128 };
```

Python (das Dictionary wird als `options` im JSON-Body gesendet):

```python
options = {"temperature": 0.2, "top_p": 0.9, "seed": 42, "num_predict": 128}
```

## Ein fairer Vergleich

1. Modell-ID und Digest, Quantisierung, Runtime und Backend, vollständige Eingabe einschließlich Template, Kontext- und Ausgabelimit festhalten. Für C# und Python zunächst denselben tatsächlichen Request vergleichen. Keine echten vertraulichen Prompts ins Protokoll schreiben.
2. Je eine Variable ändern, z. B. Temperatur 0,2 gegen 0,7 bei gleichbleibendem Top-p. Erst mit gleichem Seed vergleichen; anschließend mehrere vorher benannte Seeds verwenden, damit die Wahl nicht auf einem einzelnen günstigen Lauf beruht. Jeden Versuch in einer neuen Sitzung starten und Cache-/Lastbedingungen getrennt protokollieren.
3. Sachliches Soll, Format und kontrolliertes Ende getrennt bewerten. Eine gleich formulierte falsche Antwort ist reproduzierbar, aber falsch. Eine abgeschnittene Antwort ist kein Format-Pass; und syntaktisch korrektes JSON ist kein Freigabenachweis. [Structured Outputs](../dotnet/ollama-structured-outputs.md)
4. Für einen geteilten lokalen Server Wartezeit und Ausgabedauer getrennt messen. Erst aus fachlicher Akzeptanz und stabiler Nutzung ein Profil auswählen, nicht aus „mehr Kreativität“ oder der schnellsten Einzelantwort.

**Prüfstand:** Quellengestützter Prüfplan mit zwei gleich aufgebauten Optionsbeispielen; kein ausgeführter C#-, Python- oder Modelllauf.
