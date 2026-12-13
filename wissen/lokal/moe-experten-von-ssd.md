---
title: "MoE-Experten von SSD laden: Was der M5-Versuch tatsächlich zeigt"
kind: guide
updated: 2026-12-13
tags: [lokal, inference, moe, transformers, performance]
---

# MoE-Experten von SSD laden: Was der M5-Versuch tatsächlich zeigt

Tarek Ziadé hat experimentell gezeigt, wie sich Qwen3.8-Flash-Next auf einem MacBook Pro M5 mit 32 GB Unified Memory ausführen lässt, obwohl der Gewichtsbestand nicht in den Speicher passt. Dafür lädt der Prototyp nur die ausgewählten Experten nach. Das ist ein Befund zur Speicherplatzierung und Rechenpipeline, kein Nachweis für schnelle Coding-Agenten oder eine Betriebsfreigabe. [Versuchsbericht vom 18.11.2026](https://huggingface.co/blog/moe-expert-streaming).

## Vier Speicherbereiche, vier unterschiedliche Aufgaben

| Bereich | Was darin liegt | Rolle im Versuch |
| --- | --- | --- |
| Experten auf SSD und Expertencache | Gewichte der routbaren MoE-Experten. Der Router wählt je Schicht und Token eine Teilmenge. | Ein Treffer nutzt den vorhandenen Slot; bei einem Fehltreffer holt der Prototyp den gewählten Experten von SSD. Der begrenzte Cache hält wiederverwendbare Gewichte, nicht den Gesprächskontext. |
| KV-Cache | Laufzeitzustand der Attention aus verarbeiteten Tokens. | Wächst abhängig von Kontext und Runtime. Er bleibt ein eigener Speicherposten, selbst wenn alle gerade benötigten Experten im Gewichtscache liegen. |
| n-Gramm-Tabelle | Gelernte Einbettungen, die über kurze Tokenfolgen nachgeschlagen werden. | Im beschriebenen Modell eigener SSD-Pfad für abgefragte Zeilen. Sie wird weder vom Expertencache noch vom KV-Cache ersetzt. |
| Dichte bzw. weiterhin residente Modellteile | Gewichte, die nicht beliebig als selten genutzte Experten behandelt werden können, etwa allgemeine Projektionen. | Sie belegen weiterhin Speicher und verursachen Verkehr im Speicherbus; die Wahl ihrer Quantisierung kann den Vergleich verändern. |

Die [Qwen-Modellkarte](https://huggingface.co/Qwen/Qwen3.8-Flash-Next#model-overview) weist 125 Mrd. Parameter für den Sprachmodellteil mit 6 Mrd. aktivierten, zusätzlich 51 Mrd. für die n-Gramm-Einbettung und 4 Mrd. für MTP aus. Pro MoE-Schicht sind 10 geroutete und ein geteilter Experte aktiv. Parameterzahlen sind keine Byteangaben. Ziadés erste Variante nennt 49 GB für quantisierte Experten auf SSD und ein Budget von 12 GiB für ihren Device-Cache; das ist weder die Gesamtgröße der Modellartefakte noch der Gesamtbedarf. Auf diesem Mac teilen CPU und GPU die 32 GB System- und Grafikspeicher; die Zahl ist nicht mit einer separaten 32-GB-GPU gleichzusetzen. [Versuchsaufbau und Artefakte](https://tarekziade-moe-expert-streaming.static.hf.space/details.html), [Apple: technische Daten](https://www.apple.com/macbook-pro/specs/).

## Was auf demselben M5 gemeldet wurde

| Messung | Optimierter Transformers-Prototyp | Strata 0.1.60 |
| --- | ---: | ---: |
| Kurzer Decode, 200 Ausgabetokens | 13,9 Tok/s | 14,8 Tok/s |
| Prefill des 4K-Prompts | 228 Tok/s | 220 Tok/s |
| Decode nach dem 6K-Dokument | 12,4 Tok/s | 13,7 Tok/s |

Die Tabelle übernimmt die **abschließende** Gegenüberstellung des [Versuchsberichts](https://huggingface.co/blog/moe-expert-streaming#closing-the-gap), nicht eine eigene Messung. Die [Aufbaudetails](https://tarekziade-moe-expert-streaming.static.hf.space/details.html) nennen denselben Tokenizer, 4.059 bzw. 6.062 Eingabetokens, greedy Decode, deaktiviertes Thinking und MTP, keine spekulativen Drafts und keinen wiederverwendeten Prompt. Strata lief mit IQ3_XXS, einem gemeldeten 12-GB-Expertenbereich und drei Runden. Im optimierten Transformers-Pfad wechselte der Autor auch zu Stratas quantisierten Gewichten; Änderungen an Prefill-Chunks, Laufzeitkernels und Cache-Verhalten kamen hinzu. Gleiche Maschine und Prompts sind daher kein Ein-Faktor-Versuch zur Wirkung von SSD-Streaming.

Die Details-Seite führt daneben Zwischenstände mit rund **13,7 / 219 / 11,4 Tok/s** für Transformers. Diese Werte nicht als exakte Rohdaten der abschließenden Zeile ausgeben. Die [veröffentlichte Strata-Messdatei](https://tarekziade-moe-expert-streaming.static.hf.space/results/strata_m5/strata_iq3xxs_m5_3rounds.json) und der [Artefaktindex](https://huggingface.co/api/spaces/tarekziade/moe-expert-streaming/tree/main?recursive=true) ermöglichen, Varianten getrennt weiterzuverfolgen. Die separate A10G-Tabelle im Blog verwendet dagegen **Qwen3.6-35B-A3B** auf einer GPU mit 24 GB, andere Formate und Offload-Konfigurationen. Sie sagt nichts darüber, welcher Ansatz für den M5 oder eine andere GPU schneller ist.

## Prototyp, nicht allgemeine Runtime-Funktion

[Transformers #50717](https://github.com/huggingface/transformers/pull/50717) war am 10.12.2026 offen, Draft und ungemergt (Head `3a11816051e8c708256e8690b5e8e96dad6fb68d`). Der Autor beschreibt die Implementierung ausdrücklich als Proof of Concept. Der Mac-Versuch stützt sich auf einen modellbezogenen Pfad und MPS/Metal-Optimierungen. Daraus folgen keine stabile Transformers-API, keine Zusage für Windows, Linux oder CUDA und keine Freigabe zur Übernahme. Die allgemeine [Accelerate-Dokumentation](https://huggingface.co/docs/accelerate/concept_guides/big_model_inference) beschreibt stattdessen eine modulweise Geräteplatzierung mit CPU- und Disk-Offload. „Offload“ allein sagt nicht, ob Gewichte geroutet auf SSD gelesen, aus RAM übertragen oder auf einer anderen Recheneinheit verarbeitet werden.

## Wie sich das für einen Agenten bewerten lässt

1. **Gleiche Aufgabe, gleicher Vertrag.** Fixiere Modellrevision, Quantisierung, Engine, Kontext, Ausgabegrenze, Thinking und Werkzeuge. Prüfe dieselben Aufgaben anhand tatsächlicher Ergebnisse, etwa eines reproduzierbaren Tests oder eines validierten Artefakts.
2. **Antwortbeginn und Abschluss getrennt erfassen.** Messe Queue-Wartezeit, Zeit bis zum ersten Modell-Token und zum ersten sichtbaren Antworttoken, Prefill, Decode, Werkzeugzeiten sowie Dauer bis zum geprüften Aufgabenabschluss. Notiere Abbrüche und Wiederholungen getrennt. Siehe [Prefill und KV-Cache](../dotnet/lokale-inferenz-prefill-und-kv-cache.md) und [Run-Budgets](../agentic/kontext-und-run-budgets.md).
3. **Speicher und Last dazunehmen.** Wiederhole kalte und warme Läufe, kurz und lang, erst einzeln und dann mit begrenzter Parallelität. Berichte Peak des Prozesses und des Geräts getrennt, dazu Speicherdruck, Swap und tatsächliche SSD-Leseaktivität; Cache-Treffer nur dann ausweisen, wenn die Runtime genau dafür einen Zähler bietet.
4. **Erfolg vor Tok/s.** Eine gute Decode-Rate bei kurzer Antwort und ausgeschaltetem Thinking beantwortet weder die Qualitätsfrage noch die Zeit für mehrstufige Arbeit. Die [Grundlagen zu Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) trennen Erfolg und Latenz; der Versuch ergänzt dafür den Blick auf unterschiedliche Speicherpfade.

**Prüfumfang:** Öffentliche Primärquellen, PR-Status und kleine veröffentlichte Benchmark-Dateien geprüft. Keine Modellgewichte heruntergeladen, nichts installiert, keine eigenen Laufzeit- oder Qualitätstests und kein Zugriff auf Firmeninfrastruktur.

## Strata als LocalAI-Backend ist eine separate Integration

**Quellenprüfung 11.12.2026; Bezug [#74](https://github.com/MaikHo/AI-KnowledgeBase/issues/74).** [LocalAI beschreibt Strata als experimentelles Backend](https://localai.io/docs/models/engines/strata/). LocalAI startet die Engine als Kindprozess und spricht deren Zeilenprotokoll; die API-Fassade ist nicht die Engine selbst. Die Dokumentation weist für diese Integration einen Request gleichzeitig aus. Das beschreibt den Backend-Pfad, nicht die Parallelleistung aller Strata-Builds. LocalAI hält Version und Prüfsumme je Plattformpaket separat fest; Modellformat, verwendeter CUDA-Build, Treiber und Lizenzen müssen zum konkreten Profil passen. Die dort aufgeführten Leistungszahlen sind teilweise Herstellerangaben und keine LocalAI-eigenen Messungen. Der geteilte [LinkedIn-Beitrag von Jens Brandes](https://www.linkedin.com/posts/jens-brandes-b4b07823b_localai-cuda-strata-share-7536232238414389248-8-PU/) ließ sich nicht verifizieren; ihm werden hier keine Messwerte zugeschrieben.

**Folge:** Erst Schnittstellenverträglichkeit und den tatsächlich geladenen Modellpfad prüfen; für Eignung unter paralleler Last gelten eigener Agentenlauf und Wartezeit eines zweiten Nutzers. Kein Vorschlag, eine bestehende Runtime zu ersetzen. Kein Download, keine Installation und keine eigene GPU-Messung.

## llama.cpp: GPU-Experten-Cache und SSD-Zugriff sind zwei verschiedene Dinge

**Quellstand 13.12.2026:** Die [versionsgebundene Upstream-Dokumentation](https://github.com/ggml-org/llama.cpp/blob/ade310008647ae40fd48287d0eab6563c061fc31/docs/moe-cache.md) beschreibt mit `--moe-cache-mib` ein GPU-Cache-Budget für Expertengewichte; die dokumentierte Voreinstellung 0 schaltet den Cache aus. Cache-Treffer laufen auf dem Gerät. Bei Fehlzugriffen können Gewichte aus dem Hostspeicher zur GPU übertragen werden; je nach Konfiguration kann ein Anteil der Fehlzugriffe auch auf der CPU berechnet werden. Das ist zunächst **RAM ↔ GPU**. Der zusätzliche Pfad **SSD → RAM → GPU** wird erst relevant, wenn benötigte Gewichte nicht im RAM bzw. OS-Page-Cache liegen. Der beschriebene Direct-I/O-Pfad gilt unter besonderen Bedingungen für nicht gepinnte, per mmap eingebundene Host-Experten. Der Schwellenwert in der Doku bezieht sich auf den Umfang dieser Experten im Verhältnis zum verfügbaren RAM bzw. cgroup-Limit, nicht auf den GPU-Speicher.

**Prüfvorschlag, nicht ausgeführt:** Eine gepinnte Runtime und eine GGUF-Datei auf derselben Maschine vergleichen. Erst ohne Cache, dann mit festem Budget und identischem Kontext; kalten Dateicache und warmen Lauf getrennt ausweisen. Neben fachlich vollständigen Ausgaben, RAM/VRAM und SSD-Lesevolumen die Wartezeit einer zweiten Anfrage bis zur ersten sichtbaren Ausgabe erfassen. Ein warmer Cache kann einen kalten Lauf nicht ersetzen. Der dokumentierte llama.cpp-Stand belegt weder die Option in Ollama noch einen Geschwindigkeitsgewinn auf einer anderen Maschine.
