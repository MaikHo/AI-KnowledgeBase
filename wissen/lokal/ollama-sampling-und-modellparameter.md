---
title: "Ollama-Sampling: Temperatur, Top-p und Seed gezielt vergleichen"
kind: guide
updated: 2027-01-01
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

## Praxisprobe: Fehlender Sampler-Parameter ist nicht automatisch ein Default

Ein Client kann ein Feld weglassen, als JSON-`null` senden oder ausdrücklich auf `0` setzen. Das ist beim Wechsel zwischen nativer Ollama-API und OpenAI-kompatiblen Endpunkten relevant: Je nach Serverversion werden fehlende Felder unterschiedlich in den nativen Request übersetzt. Ein Benchmark mit demselben Prompt und demselben Seed ist dann noch kein Vergleich desselben Sampling-Profils.

**Quellenstand 01.01.2027:** Die gepinnten Konverter für Chat Completions und Completions in [v0.34.4](https://github.com/ollama/ollama/blob/b2da9e468af2479058ae18c6d908ed29de410684/openai/openai.go#L680-L706) und [v0.40.26](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/openai.go#L785-L809) unterscheiden sich: Der ältere Chat-Konverter setzt bei fehlender Temperatur bzw. Top-p je 1.0; der neuere fügt diese Optionen nur bei ausdrücklich vorhandenem, nicht-null Wert ein. Beim älteren [Text-Completions-Konverter](https://github.com/ollama/ollama/blob/b2da9e468af2479058ae18c6d908ed29de410684/openai/openai.go#L830-L852) wird auch ein ausdrücklich gesetztes `top_p: 0` durch 1.0 ersetzt. Im [neueren Konverter](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/openai.go#L932-L954) bleibt Null als Zahl erhalten. Auch [Responses alt](https://github.com/ollama/ollama/blob/b2da9e468af2479058ae18c6d908ed29de410684/openai/responses.go#L727-L744) und [Responses neu](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/responses.go#L860-L871) behandeln fehlende Temperatur verschieden.

Die [ursprüngliche](https://github.com/ollama/ollama/blob/b2da9e468af2479058ae18c6d908ed29de410684/server/routes.go#L129-L151) und [aktuelle Serverauflösung](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/server/routes.go#L140-L162) beginnen jeweils mit den API-Defaults, übernehmen GenerationDefaults und Modelloptionen und zuletzt die Request-Optionen. `api.Options.FromMap` überspringt hierbei explizite nil-Werte; ein tatsächlich vorhandener Zahlenwert kann die zuvor gesetzte Option überschreiben. Siehe die [neue Originalimplementierung](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/api/types.go#L1270-L1317). Die kompatible [Middleware](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/middleware/openai.go#L471-L483) serialisiert den konvertierten nativen Request erneut.

### Gemessene Konverterwerte

Die [reproduzierbare Go-Quellenprobe](../../beispiele/ollama-sampler-defaults/README.md) verwendet die tatsächlichen Konverter und `api.DefaultOptions`/`api.Options.FromMap` beider Quellstände. Sie setzt synthetische GenerationDefaults 0,40/0,60 und Modelloptionen 0,25/0,50, überträgt die konvertierten Optionen erneut per JSON und prüft dann die resultierenden Optionswerte. Die Tabelle zeigt Temperatur/Top-p, **nicht** das Verhalten eines Modells:

| Endpunkt / Request | 0.34.4 | 0.40.26 |
| --- | --- | --- |
| Native Chat, weggelassen oder null | 0,25 / 0,50 | 0,25 / 0,50 |
| Chat Completions, weggelassen oder null | 1,00 / 1,00 | 0,25 / 0,50 |
| Text Completions, weggelassen oder null | 1,00 / 1,00 | 0,25 / 0,50 |
| Responses, weggelassen oder null | 1,00 / 0,50 | 0,25 / 0,50 |
| Native Chat, Chat Completions, Responses, beide explizit 0 | 0,00 / 0,00 | 0,00 / 0,00 |
| Text Completions, beide explizit 0 | 0,00 / 1,00 | 0,00 / 0,00 |
| Alle vier, explizit 0,30 / 0,70 | 0,30 / 0,70 | 0,30 / 0,70 |

Die älteren Responses-Metadaten bilden den effektiven Wert ebenfalls nicht vollständig ab: Bei weggelassenen Werten enthält die direkte `ToResponse`-Ausgabe 1/1, obwohl in der Probe der Modellwert 0,50 für Top-p erhalten bleibt. Die neuere direkte Ausgabe enthält null/null für die weggelassenen Requestfelder. Die Konverter geben also nicht zwingend eine bestätigte effektive Runner-Konfiguration zurück. [Alter Metadatenaufbau](https://github.com/ollama/ollama/blob/b2da9e468af2479058ae18c6d908ed29de410684/openai/responses.go#L1340-L1352), [neuer Metadatenaufbau](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/responses.go#L1493-L1507). Der neue Quellkommentar erlaubt dem Aufrufer, tatsächlich aufgelöste Werte zu ergänzen; diese Probe ruft den Konverter direkt und nicht einen vollständigen Server auf.

**Empfehlung:** Für reproduzierbare Vergleiche explizite, geeignete Parameter und den wirklich gesendeten JSON-Body festhalten. In C# nullable Optionsfelder nicht versehentlich als gesetzte 0 serialisieren; in Python weggelassene Schlüssel nicht automatisch durch 0 ersetzen. Wer Modellstandards verwenden will, muss Version und Route bewusst prüfen. Aus `top_p: 0` im Optionsobjekt folgt noch nicht, dass eine konkrete Engine diesen Wert annimmt oder wie sie dabei sampelt. Nachweis der aufgelösten Werte und tatsächliche Ausgabe/Qualität getrennt prüfen.

**Abgrenzung:** 16 Fälle pro Version mit echten Go-Konvertern und Optionsfunktionen, synthetische Vorgaben und JSON-Roundtrip; kein kompletter HTTP-Server, kein Modell, kein Runner, kein Token-/Qualitätsbenchmark und keine Ausführung der C#/Python-SDKs. Handbuch [Kapitel 1.1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/01_Grundlagen_von_KI_und_LLMs/01_Sprachmodelle.md#technische-diagnose-und-entscheidung) trennt Decoder-Einstellungen bereits von fachlicher Richtigkeit; die endpunktspezifische Vertiefung verbleibt hier.

## Ein fairer Vergleich

1. Modell-ID und Digest, Quantisierung, Runtime und Backend, vollständige Eingabe einschließlich Template, Kontext- und Ausgabelimit festhalten. Für C# und Python zunächst denselben tatsächlichen Request vergleichen. Keine echten vertraulichen Prompts ins Protokoll schreiben.
2. Je eine Variable ändern, z. B. Temperatur 0,2 gegen 0,7 bei gleichbleibendem Top-p. Erst mit gleichem Seed vergleichen; anschließend mehrere vorher benannte Seeds verwenden, damit die Wahl nicht auf einem einzelnen günstigen Lauf beruht. Jeden Versuch in einer neuen Sitzung starten und Cache-/Lastbedingungen getrennt protokollieren.
3. Sachliches Soll, Format und kontrolliertes Ende getrennt bewerten. Eine gleich formulierte falsche Antwort ist reproduzierbar, aber falsch. Eine abgeschnittene Antwort ist kein Format-Pass; und syntaktisch korrektes JSON ist kein Freigabenachweis. [Structured Outputs](../dotnet/ollama-structured-outputs.md)
4. Für einen geteilten lokalen Server Wartezeit und Ausgabedauer getrennt messen. Erst aus fachlicher Akzeptanz und stabiler Nutzung ein Profil auswählen, nicht aus „mehr Kreativität“ oder der schnellsten Einzelantwort.

**Prüfstand:** Quellengestützter Prüfplan mit zwei gleich aufgebauten Optionsbeispielen; zusätzliche versionsgebundene Go-Quellenprobe oben; kein ausgeführter C#-, Python-, vollständiger Server- oder Modelllauf.
