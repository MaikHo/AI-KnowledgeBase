---
title: "Lokales Modellrouting: Warum ein langer Prompt kein großes Modell verlangt"
kind: guide
updated: 2026-12-10
tags: [lokale-llms, qwen, modellrouting, benchmark, kv-cache]
description: "Was ein Qwen-Homelab-Vergleich tatsächlich zeigt und wie man Modellwahl, Kontextkosten und Ergebnisqualität getrennt prüft."
---

# Lokales Modellrouting: Warum ein langer Prompt kein großes Modell verlangt

Die Länge des Prompts hilft bei der **Ressourcenplanung**. Welches Modell die Aufgabe zuverlässig lösen kann, muss man getrennt prüfen. Ein langes Dokument mit einem eindeutigen Suchauftrag kann fachlich einfacher sein als eine kurze, mehrdeutige Änderung am Quellcode.

## Was beobachtet wurde

**Fremdmessung; Quelle geprüft am 10.12.2026.** [Der öffentliche Homelab-Bericht](https://de.linkedin.com/posts/volker-grabbe_homelab-llm-localai-activity-7536709130380824576-VUjg) beschreibt ein Worträtsel mit demselben Prompttext und nach Angaben des Autors 40.532 Tokens. Qwen3.5-9B auf der RTX 4070 löste es korrekt, Qwen3.8-27B auf einer Radeon nicht. Gemeldet wurden 3.565 gegenüber 1.033 Tokens/s beim Prefill, also rund 3,45-mal so viel für das **gesamte erste Setup**, nicht für die Modellgröße allein. Bei vier Rechenaufgaben berichtet der Autor 4/4 für den 27B mit Thinking und 1/4 für den 9B. Daraus folgt weder eine Qualitätsrangliste noch eine belastbare Zuordnung „Worträtsel → klein, Rechnen → groß“.

CPU/GPU-Aufteilung, Backend, Quantisierung, Prompt-Template, tatsächlicher Cache-Treffer und Thinking-Profil müssen für einen kausalen Vergleich kontrolliert oder erfasst sein. Derselbe sichtbare Text ist nicht automatisch dieselbe tokenisierte Eingabe inklusive Chat-Template. Der Bericht liefert keinen vollständigen Messaufbau, der die Ursache der Leistungsdifferenz isoliert; auch seine separate Beobachtung zum Host-RAM erlaubt keine Vorhersage für eine andere GPU.

## Was die Modellkonfiguration zum KV-Cache sagt

Die veröffentlichten Konfigurationen von [Qwen3.5-9B](https://huggingface.co/Qwen/Qwen3.5-9B/blob/adf92718afd26af732696aea9e8d5a917148131d/config.json) und [Qwen3.8-27B](https://huggingface.co/Qwen/Qwen3.8-27B/blob/f8da4afee6ecfe80f98795d2685d1569a5a74a57/config.json) nennen 32 bzw. 64 Text-Layer. In beiden ist nur jeder vierte ein Full-Attention-Layer. Bei vier KV-Heads, Head-Dimension 256 und angenommenen zwei Bytes je Element ergeben acht bzw. sechzehn solcher Layer rechnerisch **32 bzw. 64 KiB pro Token für die Standard-K/V-Tensoren**. Das Verhältnis 2:1 passt damit unter diesen Annahmen für diesen Teil, nicht als allgemeines Gesetz. 40.532 Tokens ergeben so rund 1,24 bzw. 2,47 GiB. Das ist eine Rechnung, keine Laufzeitmessung. Sie umfasst weder den Zustand der übrigen Layer noch Gewichte, reservierte Kapazität, parallele Slots oder Backend-Puffer. Welche Bestandteile Probe und Speicheranzeige im Bericht genau erfassen, bleibt offen. Der [Prefill/KV-Guide](../dotnet/lokale-inferenz-prefill-und-kv-cache.md) trennt diese Messgrößen.

## Wie sich eine bessere Regel prüfen lässt

1. **Qualität und Tempo getrennt vergleichen.** Eine GPU, ein Backend in derselben Version, Modellrevision und Quantisierung je Kandidat festhalten. Gleiche fachliche Testfälle und gleiches Ausgabelimit verwenden, effektives Template und Tokens protokollieren. Thinking getrennt als Versuchsvariable behandeln. Frische und wiederverwendete Präfixe getrennt testen.
2. **Pro Aufgabenklasse überprüfbare Sollwerte vorgeben.** Dokumentfrage: richtige Fundstelle und richtige Antwort, auch wenn Belege fehlen. Strukturierter Tool-Vorschlag: erlaubtes Werkzeug und exakt erwartete Argumente, ohne reale Ausführung. Coding-Aufgabe: richtige Änderung an einer synthetischen Codebasis mit vorgegebenen Tests. Kurze und lange Kontexte pro Klasse einsetzen, damit „lang“ nicht mit „schwierig“ verwechselt wird.
3. **Wirtschaftlichkeit am verwertbaren Ergebnis messen.** Korrektheit, Abbruch, Zahl der Wiederholungen und Hochstufungen, Zeit bis zur ersten sichtbaren Antwort, Gesamtlaufzeit und Peak-VRAM je Klasse auswerten. [Ollamas Chat-API](https://docs.ollama.com/api/chat) liefert separate Laufzeitzähler; [llama-bench](https://github.com/ggml-org/llama.cpp/blob/master/tools/llama-bench/README.md) misst getrennt Promptverarbeitung und Generierung mit Wiederholungen, aber keine fachliche Qualität.
4. **Mit einer einfachen Regel starten.** Zuerst überflüssigen Kontext weglassen, ohne Anweisungen oder Belege zu verlieren. Standardmodell beibehalten, bis ein kleineres Profil dieselbe fachliche Abnahme für eine klar abgegrenzte Klasse besteht. Bei fehlgeschlagener Validierung gezielt an das Standardmodell abgeben und beide Versuche im Auftragsbudget zählen. Kein stiller Wechsel des Providers. [RouteLLM (ICLR 2025)](https://proceedings.iclr.cc/paper_files/paper/2025/hash/5503a7c69d48a2f86fc00b3dc09de686-Abstract-Conference.html) untersucht lernende Router für den Zielkonflikt zwischen Kosten und Qualität; die Studie ersetzt keine Prüfung des eigenen lokalen Profils.

**Prüfstatus:** Quellen und Rechnung geprüft. Keine Reproduktion des Homelab-Benchmarks, keine eigene GPU-Messung, keine Änderung an einer Modellkonfiguration.

## Praxisbericht: Planen, Ausführen und Prüfen aufteilen

**Fremdbericht, geprüft 11.12.2026; Bezug [#84](https://github.com/MaikHo/AI-KnowledgeBase/issues/84).** [Artur Kuksin](https://de.linkedin.com/posts/artur-kuksin_claude-plant-qwen-schreibt-claude-pr%C3%BCft-activity-7535621066040246272-kZ77) beschreibt drei Änderungen mit 19 Teilaufträgen. Claude liest und plant, lokales Qwen in LM Studio setzt kleine Änderungen um, Claude prüft die Änderungen und startet Tests. Ein konkret genannter Fehler: Eine im Auftrag nicht aufgeführte Testdatei blieb unangetastet. Der Autor berichtet etwa 2 Mio. lokal gelesene Tokens und 150.000 lokal generierte, gegenüber 145.000 von Claude generierten Tokens. Das sind ungefähr 51 % der **gemeldeten Ausgabetokens**; es fehlen eine reine Vergleichsausführung, entsprechende Cloud-Eingabezähler und ein Kosten- oder Energievergleich. Für deutsche Fachsprache ist seine Beobachtung kein allgemeiner Modelltest.

**Übertragbare Arbeitsregel:** Den Auftrag mit Basisrevision, erlaubten Dateipfaden, ausdrücklich genannten Testdateien und Abnahmekriterien übergeben. Braucht der Ausführer eine nicht freigegebene Datei, meldet er die Lücke, statt sie zu verschweigen oder den Umfang eigenmächtig auszuweiten. Der Reviewer arbeitet am exakten Diff und prüft das Testergebnis unabhängig von der Modellmeldung. Ein lokaler Worker macht den Gesamtprozess nicht automatisch lokal: Sobald Planung oder Review Quellcode, Diff oder Logs an einen Cloud-Dienst übertragen, ist die Datenroute separat zu erlauben. Die Rollen lassen sich auch vollständig lokal erproben; Qualität, Laufzeit, Nacharbeit und Wartezeit für andere Nutzer bleiben zu messen. Keine eigene Reproduktion.
