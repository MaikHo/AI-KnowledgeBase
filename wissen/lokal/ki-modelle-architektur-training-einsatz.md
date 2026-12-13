---
title: "KI-Modelle einordnen: Architektur, Training und Einsatz"
kind: guide
updated: 2026-12-13
tags: [modelle, lokale-llms, moe, multimodal, modellwahl]
---

# KI-Modelle einordnen: Architektur, Training und Einsatz

Ein Sprachmodell kann zugleich ein Mixture-of-Experts-Modell und vergleichsweise klein sein. Die Begriffe beantworten verschiedene Fragen. Den Anlass liefert [Patrik Landolts Übersicht](https://de.linkedin.com/posts/patrik-s-landolt_8-ki-modellarchitekturen-jede-mit-ihrem-activity-7529816399578488832-igsM); die Zuordnung unten stützt sich auf die Originalpublikationen, geprüft am 13.12.2026.

| Kürzel | Welche Frage beantwortet es? | Beispiel und Grenze |
| --- | --- | --- |
| **LLM** – Large Language Model | Modellfamilie und grobe Größenordnung | [Qwen3](https://arxiv.org/abs/2505.09388) enthält dichte und MoE-Sprachmodelle. Bei autoregressiven Varianten entsteht Text schrittweise als Folge von Tokens. LLM allein legt weder einen bestimmten Aufbau noch ein Reasoning-Profil fest. |
| **LCM** – Large Concept Model | Welche Einheit sagt das Modell voraus? | Metas [LCM-Studie](https://arxiv.org/abs/2412.08821v2) verwendet Satzrepräsentationen im SONAR-Raum und untersucht mehrere Verfahren. Diffusion ist eine Variante, nicht die Definition. Das Paper belegt keinen allgemeinen Vorteil für lange Dokumente. |
| **LAM** – Large Action Model | Was soll aus dem beobachteten Zustand folgen? | [Microsoft Research](https://arxiv.org/abs/2412.10047) untersucht Modelle, die Aktionen in einer Umgebung auswählen. Der Name legt keinen einheitlichen Layer-Aufbau fest. Ein Aktionsvorschlag ist weder seine Ausführung noch eine Berechtigung. |
| **MoE** – Mixture of Experts | Welcher Teil des Modells rechnet für diese Eingabe? | Im [Switch Transformer](https://arxiv.org/abs/2101.03961) wählt ein Router einen Experten für ein Token; andere MoE-Modelle verwenden andere Regeln. Aktive Parameter sagen nicht, wie viele Gewichte der konkrete Server im Speicher halten oder nachladen muss. |
| **VLM** – Vision Language Model | Welche Eingaben kann das Modell gemeinsam verstehen? | Der [Qwen2.5-VL-Bericht](https://arxiv.org/abs/2502.13923) beschreibt die Verarbeitung von Bildern und Sprache mit einem Vision Transformer. Zwei getrennte Text- und Bild-Encoder sind keine allgemeine Voraussetzung für VLMs. |
| **SLM** – Small Language Model | Wie groß ist das Modell relativ zu Alternativen? | Die [Qwen3-Familie](https://arxiv.org/abs/2505.09388) zeigt eine breite Größenspanne. Quantisierung verändert die Repräsentation der Gewichte; sie definiert kein SLM und belegt nicht, dass es für ein bestimmtes Gerät oder eine Aufgabe geeignet ist. |
| **MLM** – Masked Language Model | Mit welchem Trainingsziel lernt das Modell? | [BERT](https://arxiv.org/abs/1810.04805) sagt maskierte Tokens mit linkem und rechtem Kontext voraus. Das Trainingsziel ist keine fertige Suchanwendung und kein fertiger Klassifikator. |
| **SAM** – Segment Anything Model | Welche Ausgabe liefert dieses konkrete Modell? | Das [Originalpaper](https://arxiv.org/abs/2304.02643) beschreibt promptbare Bildsegmentierung. Die Ausgabe ist eine Pixelmaske, etwa für den markierten Gegenstand, nicht die Erklärung einer Seite oder deren OCR-Text. |

## Was sollte man sich merken?

- Für eine Bildaufgabe entscheidet das gewünschte Ergebnis: Pixelmaske, Text mit Seitenbeleg oder fachliche Erklärung. Erst daraus folgt die Wahl des Werkzeugs.
- Ein MoE-Router **im Modell** wählt Experten während der Inferenz. [Modellrouting im Host](qwen-modellrouting-und-kontextlaenge.md) wählt dagegen ein Modell oder Profil für den Auftrag. Keines davon belegt die Kapazität für parallele Anfragen.
- Bei Agenten getrennt prüfen: Was schlägt das Modell vor? Was erlaubt der Host? Ist die gewünschte Wirkung nachgewiesen?

**Prüfstatus:** Literaturabgleich. Keine Modelle installiert oder getestet und keine Leistungsrangliste abgeleitet.
