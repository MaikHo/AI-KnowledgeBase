---
title: "Lokale Inferenz: KV-Budget, Prefill und Decode getrennt planen"
kind: guide
updated: 2026-12-07
tags: [lokale-llms, ollama, prefill, kv-cache, benchmark, orchestrierung]
---

# Lokale Inferenz: KV-Budget, Prefill und Decode getrennt planen

**Entscheidung:** Ein Kontext, der in den Speicher passt, ist noch kein Kontext, der unter Last schnell genug antwortet. Plane drei getrennte Budgets: gleichzeitiger Speicherbedarf, Wartezeit bis zur ersten sichtbaren Antwort und Decode-Leistung. Der Durchsatz über alle aktiven Aufträge genügt nicht als Annahmekriterium für interaktive Arbeit.

## Fakten und Grenzen

1. **Speicher:** Modellgewichte, wachsender Key/Value-Cache, bei Hybridmodellen weitere Zustände und temporäre Puffer getrennt kalkulieren. Auch Modellquantisierung und Cache-Datentyp sind verschiedene Angaben. Eine KV-Faustformel für die Standard-K/V-Tensoren lautet `Attention-Layer × 2 (K+V) × KV-Heads × Head-Dimension × Bytes je Element` pro Token. Sie umfasst weder Indexer, hybride Zustände, Rundung/Blöcke, geteilte Präfixe noch temporäre Speicherpeaks. Beispiel: 10 Attention-Layer, 2 KV-Heads, Head-Dimension 256 und BF16/FP16 ergeben **20 KiB pro Token für diese Tensoren**, keinen gemessenen Prozessverbrauch. Der [offizielle Qwen4-35B-A3B-Modellstand](https://huggingface.co/Qwen/Qwen4-35B-A3B) und die [Konfiguration](https://huggingface.co/Qwen/Qwen4-35B-A3B/blob/main/config.json) zeigen, warum man bei hybrider Attention nicht einfach alle 40 Layer in diese Formel einsetzt. Die Formel allein beweist weder einen effektiven Cache-Speicherpreis noch einen bestimmten Betriebsmodus.
2. **Prefill:** Der Server verarbeitet die Eingabe, bevor er die erste Antwort erzeugen kann. TTFT (Time to First Token) enthält aus Clientsicht zusätzlich Queueing, gegebenenfalls Modellladen und Übertragung. Der Scheduler beeinflusst, ob lange Prefills kurze interaktive Anfragen ausbremsen. [oMLX PR #4361](https://github.com/jundot/omlx/pull/4361) implementiert gebündelte Prefills für bestimmte berechtigte Chunked-Prefill-Pfade, nicht für jedes Modell, jede Konfiguration und jede Anfrage. Der Merge ist im veröffentlichten [Tag v0.8.5](https://github.com/jundot/omlx/releases/tag/v0.8.5) enthalten ([Commit-Vergleich](https://github.com/jundot/omlx/compare/4c4e290cc679044b5f1d343d3f2d30c01301176c...v0.8.5)); daraus folgt nicht, dass er bei einem konkreten Profil aktiv war.
3. **Decode:** Gesamtdurchsatz über dieselbe Wandzeit als Summe der erzeugten Tokens geteilt durch Dauer berechnen. Daneben Latenz und Rate je Request ausweisen. Mehr Parallelität kann Gesamtdurchsatz steigern und gleichzeitig einzelne Nutzer ausbremsen. Laufende Hintergrundaufträge dürfen nicht deshalb bevorzugt werden, weil sie mehr gleichzeitig erzeugte Tokens liefern.

Die [Ollama-API für Chat](https://docs.ollama.com/api/chat) dokumentiert `load_duration`, `prompt_eval_count`, `prompt_eval_duration`, `eval_count` und `eval_duration`. Diese Runtime-Werte sind nicht die aus Sicht des Clients gemessene TTFT. Wird nur am Client gemessen, lässt sich die reine Queueing-Zeit nicht aus der Differenz zu einer einzelnen Runtime-Metrik ableiten. Die [Ollama-FAQ](https://docs.ollama.com/faq#how-does-ollama-handle-concurrent-requests) beschreibt zudem eigenen Queue-/Parallelitäts- und Speicherbedarf. Apple Unified Memory und dedizierte GPU-VRAM sind kein direkt übertragbares Kapazitätsmodell.

## Kleines Versuchsdesign für ein konkretes Ollama-Profil

**Nicht ausgeführt.** Nur isolierter lokaler Dienst und künstliche Textdaten; keinerlei neue Downloads, wenn das gewählte lokale Profil nicht schon verfügbar ist. Erst Version des Servers, Modell-Digest, Gewichtsquantisierung, tatsächlichen Cache-Datentyp sofern beobachtbar, Kontext-/Outputlimit, GPU/Offload und effektive Parallelität festhalten. Nicht vom Anzeigenamen eines Modells auf seine Gewichte schließen.

| Prüfspur | Konstante bzw. Variation | Orakel |
| --- | --- | --- |
| Einzellauf | Vorab tokenisierte kurze und lange Eingaben, festes Ausgabe-Budget, Modell geladen. | Je Request TTFT bis zum ersten sichtbaren Antworttext, tatsächliche Output-Tokens und komplette Laufzeit. Protokoll-Frames ohne Antworttext zählen nicht; Reasoning optional separat messen. |
| Laststufe | 1/2/4 gleichzeitige Anfragen mit realem Eingabe- und Ausgabeumfang; kurze interaktive Anfrage gezielt während eines langen Hintergrund-Prefills anbieten. | TTFT und p95 getrennt je Klasse, Maximalwert bei kleinen Stichproben, pro Request Decode, Gesamt-Outputtokens/Wandzeit, Ablehnung und Timeout separat. |
| Cache-Kontrolle | Aufgewärmtes Modell mit frischen Präfixen gegen dieselben wiederkehrenden Präfixe; kaltes Modell separat. | Unterschiede nicht der Quantisierung oder dem Scheduler zuschreiben, wenn Cache oder Modellladen verändert wurden. Tatsächlich ausgewertete Prompt-Tokens protokollieren; Trunkierung separat als Fehlerfall erkennen. |
| Ressourcengrenze | Promptlängen und Parallelität schrittweise erhöhen; dieselbe Eingabespur nach Möglichkeit wiederholen. | Peak für VRAM bzw. Unified Memory, Prozess-/Cachemetriken falls verfügbar, Fehler und explizite Ablehnungen. Bei Speicherfehler, unerwartetem Egress oder festgelegter Zeitgrenze abbrechen. |

**Einordnung für den Orchestrator:** Kurze interaktive und lange Hintergrundaufgaben separat budgetieren; Tokenarbeit, nicht nur Anzahl Requests, begrenzen. Ein wartender Auftrag braucht nicht automatisch einen Inferenzslot. Vor einer Hochstufung die vereinbarte TTFT und Annahmerate je Klasse gemeinsam prüfen. Die [SQLite-Queue-Probe](../agentic/workflow-checkpoints.md#praxisprobe-ein-admission-limit-tauscht-wartezeit-gegen-ablehnungen) zeigt diesen Zielkonflikt für eine synthetische Anwendungsqueue, nicht für einen Modellserver. [Handbuch Kap. 2.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/05_Ollama_und_LM_Studio.md) verortet Modellladen, Queueing und Zeit bis zum ersten Token; diese Notiz ergänzt das getrennte Lastorakel.
