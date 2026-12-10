---
title: "ML lokal messen: Vorhersagelatenz und Aufwand pro geprüftem Fall"
---

# ML lokal messen: Vorhersagelatenz und Aufwand pro geprüftem Fall

Ein schneller Modellaufruf sagt weder, wie lange eine Anfrage in der Warteschlange bleibt, noch wie viel Zeit Menschen für belastbare Labels aufwenden. Für einen [ML.NET-Klassifikator](mlnet-klassifikation.md) oder einen Python-Dienst würde ich deshalb zwei getrennte Versuche planen.

## 1. Was der Client unter Last erlebt

Speichere pro synthetischer Anfrage drei monotone Zeitpunkte: geplante Ankunft, tatsächlicher Beginn und verfügbares Ergebnis. Miss daraus jeweils Verzögerung bis Beginn, Bearbeitungszeit und Ende-zu-Ende-Latenz ab der geplanten Ankunft. Wenn ein UI oder ein lokaler Modellserver dazwischenliegt, miss die wahrgenommene Latenz am aufrufenden Prozess. Verwende keine absoluten Zeitstempel von zwei Rechnern für dieselbe Differenz.

Warte nach jeder Antwort nur dann mit der nächsten Anfrage, wenn du tatsächlich diesen Einzelbenutzer-Ablauf prüfen willst. Für mehrere unabhängige Ankünfte bleibt ein fester Ankunftsplan auch bei einer Pause bestehen. Erfasse Überlast als solche: gezählt werden auch abgewiesene oder abgebrochene Anfragen. Sonst kann der p95 der verbleibenden erfolgreichen Fälle besser aussehen, während mehr Nutzer gar kein Ergebnis erhalten. Das Grundproblem der fehlenden Stichproben bei sequentieller Last beschreibt [wrk2 unter „Coordinated Omission“](https://github.com/giltene/wrk2#coordinated-omission).

### Synthetische Gegenprobe

Ein Worker bearbeitet 100 Anfragen ohne Überlappung. Anfrage Nr. 41 braucht 120 ms, alle anderen je 2 ms. Im festen Plan ist alle 10 ms eine Anfrage fällig; im zweiten Modell entsteht eine Anfrage erst, wenn die vorige fertig ist. Beide Varianten haben dieselbe Folge von Bearbeitungszeiten, aber **nicht** dieselbe Nachfrageverteilung. Sie dürfen deshalb nicht als zwei gleich belastete Server verglichen werden.

| Synthetischer Lauf | p95 Warten | p95 Bearbeitung | p95 Ende zu Ende | Maximum Ende zu Ende |
| --- | ---: | ---: | ---: | ---: |
| Fester Ankunftsplan | 70 ms | 2 ms | **80 ms** | 120 ms |
| Nächste Anfrage erst nach Antwort | 0 ms | 2 ms | **2 ms** | 120 ms |

Rechenweg: `Beginn = max(Ankunft, vorheriges Ende)`, `Ende = Beginn + Bearbeitungszeit`. Perzentil: Wert auf Rang `ceil(0,95 × n)` der aufsteigend sortierten Liste, hier Rang 95. In beiden Fällen gibt es genau einen langen Aufruf; im festen Plan warten andere Anfragen dahinter. Die Perzentile der Teilzeiten sind nicht additiv. Die Beispielrechnung wurde am 10.12.2026 mit zwei JavaScript-Implementierungen gegengeprüft. **Keine gemessene ML.NET-, Python-, Netzwerk- oder Hardwarelatenz.**

Für einen echten Lauf: denselben Eingabesatz, dieselben Zielmetriken und denselben Ankunftsplan verwenden; Warm- und Kaltstart separat behandeln. Queue-Kapazität, Stornierungen, Auslastung und Eingangs-/Abschlusszahlen mitprotokollieren. In C# eignen sich [Stopwatch.GetTimestamp und GetElapsedTime](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.stopwatch.getelapsedtime?view=net-10.0), in Python [time.perf_counter_ns](https://docs.python.org/3/library/time.html#time.perf_counter_ns). Diese APIs messen Zeit, nicht die tatsächliche Abdeckung des Messplans.

## 2. Was ein belastbares Label kostet

Für jeden Vorgang eine ID und die Modell-/Regelversion festhalten; getrennt dokumentieren: aktiv aufgewendete Prüfminuten, gegebenenfalls Nachprüfung, Zeitpunkt der finalen Entscheidung und ob bis zum Stichtag überhaupt ein Label vorliegt. Wiedervorlagen binden aktive Minuten, aber die dazwischenliegenden Kalendertage sind keine Arbeitszeit. Berichte je Kohorte sowohl **aktive Minuten je final beurteiltem Fall** als auch **Anteil beurteilter Fälle** und **Verzögerung bis zum Label**. Im Zähler der Kostenrechnung auch Arbeit an begonnenen, am Stichtag noch nicht abgeschlossenen Prüfungen berücksichtigen; die Abschlussquote hält den Nenner sichtbar. Eine zufällige oder geschichtete [Prüfstichprobe](mlnet-klassifikation.md#folgeprobe-geplante-prüfquoten-statt-bequemer-labels) verhindert, dass nur besonders leicht prüfbare Fälle das Urteil bestimmen.

## Was als Nächstes einen echten Nachweis liefert

Den bestehenden C#-Klassifikator mit synthetischen Fällen unter zwei vorab festgelegten Ankunftsraten messen und denselben Messvertrag im Python-Client gegen einen lokalen Testendpunkt gegenprüfen. Akzeptanz: jede geplante Anfrage hat genau ein beobachtbares Ende oder einen expliziten Status für Abweisung/Abbruch; Wartezeit fällt im Leerlauf nicht systematisch an und wird bei injizierter Pause sichtbar; die Auswertung nennt Umfang und Fehlerquote je Lauf. Prüfarbeit wird davon getrennt in einem Offline-Audit protokolliert. Keine Aussage über Kosten oder Geschwindigkeit eines konkreten Deployments vor diesem Lauf.

Das [Handbuchkapitel zur Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) trennt Erfolg, Kosten und Latenz. Hier wird derselbe Grundsatz für lokale Modelle auf Ankunftszeit, Ausführung und Labelarbeit konkretisiert. Für Streaming siehe außerdem [Prefill, Stream und KV-Cache](lokale-inferenz-prefill-und-kv-cache.md).
