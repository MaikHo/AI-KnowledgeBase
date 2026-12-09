---
title: "Transformers v5: Den Modellvertrag vor dem Wechsel zu Ollama prüfen"
kind: guide
updated: 2026-12-09
tags: [hugging-face, transformers, ollama, local-ai, inference]
---

# Transformers v5: Den Modellvertrag vor dem Wechsel zu Ollama prüfen

**Empfehlung für lokale .NET-Anwendungen:** Transformers als optionales Python-Referenzwerkzeug für Modellklasse, Tokenizer und Promptformat nutzen. Die Anwendung weiter gegen die Schnittstelle des lokalen Modellservers bauen. Ein Modell in Transformers zu öffnen und es in Ollama zuverlässig für denselben Agenten zu verwenden sind zwei getrennte Abnahmen.

## Was an der deutschen README nicht mehr stimmt

Die [deutsche README am geprüften Main-Commit](https://github.com/huggingface/transformers/blob/07fa062cc374bf77123f8810abbb028b23213fb8/i18n/README_de.md) nennt die `pipeline`-API und die Auto-Klassen als Einstieg. Das Grundprinzip ist nützlich. Sie zeigt daneben aber `TFAutoModel` und bietet Flax/JAX oder TensorFlow als Backend-Option der Bibliothek an. Der [v5-Migrationsleitfaden](https://github.com/huggingface/transformers/blob/dbe0f7546e32e2dc3fdc19123b303289908d2e90/MIGRATION_GUIDE_V5.md#removal-of-tensorflow-and-jax) und der [offizielle v5-Artikel](https://huggingface.co/blog/transformers-v5) dokumentieren die Entfernung dieser Bibliothekspfade und die Fokussierung auf PyTorch. Das ist keine Aussage darüber, dass sich Modellarchitekturen grundsätzlich nicht über andere Projekte mit JAX nutzen lassen.

**Geprüft:** [Transformers v5.27.0](https://github.com/huggingface/transformers/releases/tag/v5.27.0) vom 07.12.2026, Commit `dbe0f7546e32`, Code-Lizenz [Apache-2.0](https://github.com/huggingface/transformers/blob/dbe0f7546e32e2dc3fdc19123b303289908d2e90/LICENSE). Modellgewichte, Tokenizer-Dateien und ggf. zusätzlicher Modellcode unterliegen ihren eigenen Bedingungen. Abruf der Quellen: 09.12.2026.

## Drei getrennte Verträge

| Ebene | Was prüfen? | Was die Prüfung nicht beweist |
| --- | --- | --- |
| **Artefakt** | Modellrevision und Dateisatz festhalten: `config.json`, benötigte Gewichte, Tokenizer/Processor, gegebenenfalls Chat-Template und Generierungskonfiguration. Die [bereits dokumentierte Offline-Übergabe](../dotnet/modellartefakte-hugging-face-hub.md) schützt vor einem still wechselnden Download. | Gleiche Dateien garantieren weder einen unterstützten Backend-Pfad noch korrektes Chatverhalten. |
| **Transformers-Referenz** | Modellklasse passend zur Aufgabe wählen. `AutoConfig` löst die Konfiguration auf, die [Auto-Modellfabrik](https://github.com/huggingface/transformers/blob/dbe0f7546e32e2dc3fdc19123b303289908d2e90/src/transformers/models/auto/auto_factory.py#L423-L475) wählt die Klassenabbildung für die jeweilige Auto-Klasse. Für ein kausales Chat-LLM etwa `AutoModelForCausalLM`, nicht blind das allgemeine `AutoModel` aus einem Encoder-Beispiel übernehmen. | Klassenauflösung ist kein Gewichts-, Qualitäts- oder GPU-Nachweis. |
| **Ollama-Abnahme** | Konkrete Ollama-Version, Importformat, Architektur, Quantisierung und tatsächlich angewendetes Modelfile dokumentieren. Die [Import-Doku](https://docs.ollama.com/import) beschreibt Safetensors- und GGUF-Wege; bei GGUF-Import quantisiert Ollama nicht nachträglich. [TEMPLATE und Stop-Parameter](https://docs.ollama.com/modelfile) sind eigene Einstellungen. | Ein erfolgreicher Import beweist weder Prompt-/Tokenparität noch funktionierendes Tool Calling oder ausreichende Qualität. |

## Eigener Modellcode ist eine andere Vertrauensentscheidung

`auto_map` kann eine Referenz auf benutzerdefinierte Modell- oder Konfigurationsklassen enthalten. Im [v5.27.0-Code](https://github.com/huggingface/transformers/blob/dbe0f7546e32e2dc3fdc19123b303289908d2e90/src/transformers/models/auto/auto_factory.py#L423-L453) führt der zulässige dynamische Pfad über `get_class_from_dynamic_module`; die [Resolver-Funktion](https://github.com/huggingface/transformers/blob/dbe0f7546e32e2dc3fdc19123b303289908d2e90/src/transformers/dynamic_module_utils.py#L714-L798) unterscheidet vorhandenen Bibliothekscode und die Zustimmung zu fremdem Code. **`local_files_only=True` heißt „keine Downloads durch diesen Ladepfad“, nicht „Sandbox“.** Auch aus einem vorbereiteten lokalen Verzeichnis kann benutzerdefinierter Code ausgeführt werden, wenn man ihn erlaubt. Für den Standardpfad explizit `trust_remote_code=False` setzen und bei fehlender nativer Unterstützung abbrechen. Eine Code-Revision zu pinnen ist Reproduzierbarkeit, keine Ausführungsfreigabe. Zusätzlich Prozessrechte, Netz und geladene Artefakte begrenzen.

Folgender **nicht ausgeführter** Ausschnitt zeigt nur die Inspektion eines vorab geprüften, vollständigen lokalen Tokenizer-Snapshots, noch ohne Gewichte:

```python
from transformers import AutoConfig, AutoTokenizer

model_dir = "./gepruefter-snapshot"
opts = {"local_files_only": True, "trust_remote_code": False}
config = AutoConfig.from_pretrained(model_dir, **opts)
tokenizer = AutoTokenizer.from_pretrained(model_dir, **opts)
messages = [{"role": "user", "content": "Antworte mit genau einem Wort: Test."}]

token_ids = tokenizer.apply_chat_template(
    messages, tokenize=True, add_generation_prompt=True
)
print(config.model_type, token_ids)
```

Der Ausschnitt ist für einen Chat-Tokenizer mit vorhandenem Template gedacht. Fehlendes Template ist ein Befund, kein Grund, still ein anderes Format zu raten. [Hugging Face Chat Templates](https://huggingface.co/docs/transformers/main/chat_templating) erklären die Unterschiede: Start einer neuen Assistentenantwort versus Fortsetzung einer vorhandenen Antwort; bei separater Tokenisierung keine doppelten Special Tokens hinzufügen.

## Praktisches Abnahmeprotokoll für einen Modellwechsel

1. **Promptform isolieren.** Einen einsprachigen Kurzturn, einen Mehrturn-Chat und, sofern vorgesehen, genau einen synthetischen Tool-Dialog festschreiben. Rollen, Stop-Marker und Tool-Schema prüfen. Wo beide Runtimes den gerenderten Prompt oder Token-IDs offenlegen, diese getrennt vom generierten Text vergleichen. Wo das Ziel sie nicht offenlegt: **Prompt-/Tokenparität nicht nachgewiesen**.
2. **Generation isolieren.** Versionsstände, Quantisierung, Sampling, Ausgabelimit und Stop-Einstellungen notieren. Bei quantisierten Varianten nicht pauschal identischen Freitext verlangen. Stattdessen vorab festgelegte Anforderungen prüfen: z. B. keine Rollenmarker im Ergebnis, erwarteter Abbruch und korrekt validierte strukturierte Ausgabe.
3. **Agentenvertrag separat abnehmen.** Über den tatsächlichen .NET-Adapter testen, ob Tool-Name und Argumente korrekt übergeben, unbekannte Tools abgewiesen und fachliche Wirkungen unabhängig geprüft werden. Keine automatische Cloud-Ausweichroute bei fehlender Unterstützung. Versionsentscheidung erst nach diesem Test, nicht anhand eines Modellnamens.

**Nachweisgrenze:** Dokumentation und Quellcode verglichen; keine Bibliothek installiert, keine Gewichte geladen, keinen Modelllauf, keinen GGUF-/Safetensors-Import und keine Tokenparität ausgeführt. Die Prüfschritte sind Vorschläge, keine Messberichte.

## Weiterführend

- [Technisches Handbuch 11.2: Modell-Routing](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/02_Modell-Routing.md): explizite Modellfähigkeiten, erlaubte Endpunkte und begrenzter Fallback; hier konkretisiert für den Backend-Wechsel.
- [Tool Calling mit kleinen lokalen Modellen](../agentic/tool-calling-kleine-modelle.md) und [Patch- und Testnachweise mit Transformers CI](../agentic/ci-reproduktion-und-fixnachweis.md): andere Fragestellungen, keine doppelten Testnachweise.
