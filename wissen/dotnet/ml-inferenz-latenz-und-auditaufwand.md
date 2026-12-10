---
title: "ML lokal messen: Vorhersagelatenz und Aufwand pro geprüftem Fall"
kind: guide
updated: 2026-12-10
tags: [dotnet, csharp, python, machine-learning, mlnet, evaluation]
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

## Ausgeführter Folgelauf mit ML.NET und Python

Am 10.12.2026 unter Linux x64 mit .NET SDK 10.0.404, ML.NET 5.0.0 und Python 3.12.16 geprüft: Der Labor-Klassifikator trainiert auf den vorhandenen synthetischen Daten. Ein einzelner im selben Prozess aufgewärmter `PredictionEngine` wertet denselben Satz von 100 Eingaben pro Kombination aus. Der Sollzeitpunkt hängt nicht vom Ende der vorherigen Anfrage ab. Eine injizierte Worker-Pause von 80 ms vor Anfrage mit ID 40 bleibt außerhalb der eigentlichen `Predict`-Messung, aber innerhalb der Ende-zu-Ende-Zeit.

```bash
cd beispiele/mlnet-klassifikation
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet run -c Release --no-build -- trainieren ./latenz-model
dotnet run -c Release --no-build -- inferenz-latenz ./latenz-model > latenz.jsonl
python3 auswertung-latenz.py latenz.jsonl
```

| Solltakt | Injizierte Pause | p95 Ende zu Ende, Lauf 1 / 2 | Maximum, Lauf 1 / 2 |
| --- | --- | ---: | ---: |
| 2 ms | Nein | 0,005 / 0,008 ms | 0,194 / 0,395 ms |
| 2 ms | Ja | 70,159 / 70,150 ms | 80,155 / 80,147 ms |
| 20 ms | Nein | 0,773 / 0,156 ms | 15,543 / 18,573 ms |
| 20 ms | Ja | 1,604 / 0,361 ms | 80,147 / 80,157 ms |

Das Python-Skript kontrollierte in beiden Läufen je 400 Datensätze, Zeitreihenfolge und eindeutige IDs. Eine absichtlich doppelte ID wurde abgewiesen. Release-Build mit Warnungen als Fehler sowie die bisherigen CLI-Wege für Training und Vorhersage liefen. Beim ersten Build stellte sich heraus, dass die eigenständige Datei `SelectiveLabels.cs` als zweiter Top-Level-Einstieg mitkompiliert wurde. Sie ist jetzt nur vom Hauptprojekt ausgenommen und wurde als separate File-App erneut erfolgreich ausgeführt.

**Einordnung:** Bei 20 ms Takt verdeckt der p95 den einzelnen Stillstand fast vollständig; das Maximum macht ihn in beiden Läufen sichtbar. Die Schwankungen ohne injizierte Pause zeigen, dass dieser Kleinstversuch auch vom Betriebssystem und der Umgebung beeinflusst wird. Der Versuch misst keine Dienst- oder HTTP-Latenz und modelliert weder Queue-Limits noch Abweisung oder Benutzerparallelität. Das Abnahmeziel für den späteren Endpunkt bleibt die vollständige Bilanz aller geplanten Anfragen und eine getrennte Messung der Labelarbeit.

## Deterministische Vorabprüfung der Warteschlange

Der nächste Schritt prüft zuerst den Aufnahmevertrag ohne HTTP und ohne Modell. Eine [.NET-10-Dateianwendung](../../beispiele/mlnet-http-labor/QueueVertrag.cs) lässt einen Auftrag im Worker am Signal warten. Damit ist der Zeitpunkt eindeutig: Ein zweiter Auftrag belegt den einzigen Queue-Platz; der dritte muss abgewiesen werden. Jetzt wird der zweite abgebrochen, während er noch wartet. Beim anschließenden Auslesen überspringt der Worker die Berechnung und gibt den Platz für einen vierten Auftrag frei.

```bash
dotnet run beispiele/mlnet-http-labor/QueueVertrag.cs
```

**Geprüft am 10.12.2026, Linux x64, .NET SDK 10.0.404:** Vier IDs pro Lauf, drei angenommen, eine ausdrücklich abgewiesen; von den angenommenen wurde eine vor der Berechnung abgebrochen, zwei wurden berechnet. Der Test läuft ohne Sleeps; die Zehn-Sekunden-Grenze dient nur als Sicherung gegen einen hängenden Lauf. In einer getrennten Negativprobe führt der Wechsel zu `DropWrite` absichtlich zum Fehlschlag des Abweisungsorakels.

**Folge für den HTTP-Entwurf:** Einen Abbruch nach Aufnahme nicht als Überlastabweisung zählen. Der Eintrag bleibt in dieser einfachen Queue bis zum Auslesen belegt. `TryWrite(false)` bedeutet im kontrollierten Fall „voll“; in der Anwendung müssen geschlossen und voll unterscheidbar bleiben. [Microsoft dokumentiert die Unterschiede der Voll-Modi](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels#full-mode-behavior). Bei bereits begonnener Modellrechnung ist Abbruch weiterhin ein eigener Fall. Diese Probe enthält weder `Predict` noch HTTP-Transport und misst keine Latenz.

## Nächster Versuch: Welche Latenz sieht der HTTP-Client?

Der Einzelprozessversuch misst noch nicht, wann die Antwort beim Aufrufer vollständig ankommt. Für den nächsten Laborschritt bleibt das trainierte Modell mitsamt Schwellwert und SHA-256 unverändert. Neu hinzu kommen genau zwei Prozessgrenzen: ein ASP.NET-Core-HTTP-Endpunkt auf Loopback und ein separater Python-Lasttreiber. Der Vergleich untersucht den Dienstpfad, nicht die Modellqualität.

| Messpunkt | Wo erfassen? | Wofür? |
| --- | --- | --- |
| Geplanter Start → tatsächlicher Clientstart | Python, monotone Uhr mit `perf_counter_ns()` | Zeigt, ob schon der Lasttreiber hinter der Sollrate zurückbleibt. |
| Aufnahme → Workerstart → Ende von `Predict` | .NET, monotone Dauern innerhalb desselben Prozesses | Trennt Warteschlange und Modellrechnung. Eine gezielte Pause vor `Predict` separat ausweisen. |
| Clientstart → vollständiger Body | Python, dieselbe Uhr wie beim Start | Enthält Transport, Serverweg und Body; nicht mit der Modellrechnung gleichsetzen. |

Der Client plant weiter nach dem Solltakt, auch wenn vorherige Anfragen noch laufen. Er nutzt eine begrenzte Menge paralleler Requests und meldet jede deshalb nicht gestartete Anfrage mit ID; keine stille Auslassung oder automatische Wiederholung. ID und HTTP-Status verbinden Client- und Serverprotokoll. Absolute Zeitstempel verschiedener Prozesse werden nicht voneinander abgezogen. Nur die jeweiligen Dauern vergleichen.

**Server-Baseline:** Ein einziger Worker besitzt einen `PredictionEngine`, weil dessen Instanz [nicht threadsicher](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.predictionengine-2?view=ml-dotnet) ist. Eine [begrenzte Channel-Warteschlange](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) im Modus `Wait` liefert bei `TryWrite` ein ausdrückliches Nein, wenn sie voll ist; der Endpunkt kann dann für die Probe unmittelbar mit HTTP 503 antworten. Kein stiller Drop-Modus. Der von Microsoft dokumentierte [PredictionEnginePool](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/serve-model-web-api-ml-net) ist ein Kandidat für einen späteren Mehrworker-Vergleich, nicht der Ersatz für ein Queue-Limit.

**Abnahme vor der ersten Messreihe:** Einen Normalfall mit allen Antworten, einen kontrollierten Voll-Queue-Fall und einen Client-Abbruch verwenden. Die 80-ms-Pause aus dem Einzelprozessversuch wird erst nach grüner Bilanz hinzugefügt. Jede geplante ID erhält genau einen Client-Endstatus: gültige Antwort, nachgewiesene Überlastabweisung, Abbruch/Timeout, anderer Fehler oder nicht gestartet. Bei Abbruch separat prüfen, ob der Server schon angenommen bzw. berechnet hat; der Client-Status allein belegt das nicht. Die p50/p95/p99 und das Maximum nur für die explizit benannte Stichprobe angeben; abgewiesene und fehlende Antworten zusätzlich zählen. Keine Produktionsgrenzwerte aus dem Loopback-Lauf ableiten.

Quellen für den Prüfentwurf, geprüft am 10.12.2026: [Python 3.12: monotone Zeitmessung](https://docs.python.org/3.12/library/time.html#time.perf_counter_ns), Microsoft-Dokumentation zu PredictionEngine und Channels (oben) sowie das [Handbuchkapitel Observability](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/04_Observability.md) zur Trennung von Log, Metrik und Trace. Das ist ein noch nicht ausgeführter **HTTP-Prüfplan**, keine gemessene Dienstlatenz.

## Transportprüfung über echtes Loopback-HTTP

**Ausgeführt am 10.12.2026 unter Linux x64, .NET SDK 10.0.404 und Python 3.12.16:** [C#-Server](../../beispiele/mlnet-http-labor/TransportProbe.cs) und [Python-Client](../../beispiele/mlnet-http-labor/transport-probe.py) verbinden sich über echtes TCP/HTTP auf `127.0.0.1`. Das Labor bindet Kestrel an einen freien Port und gibt die Adresse aus. Es verwendet eine fiktive Berechnung statt eines ML-Modells, einen Worker, genau einen Warteplatz und vier feste IDs pro Lauf. Es misst keine Latenz.

```bash
cd beispiele/mlnet-http-labor
dotnet run TransportProbe.cs
# In einem zweiten Terminal dieselbe, neu ausgegebene Loopback-Adresse verwenden:
python3 transport-probe.py http://127.0.0.1:PORT
```

| Fall | Was der Client feststellt | Was der Server separat bestätigt |
| --- | --- | --- |
| 1 · Worker beschäftigt | Nach dem Freigabesignal vollständiger HTTP-200-Body mit passender ID. | Der erste Auftrag war vor dem Signal im Worker. |
| 2 · angenommen, dann Verbindung geschlossen | Der Client liest absichtlich keine Antwort. | Kestrel erkennt den Abbruch; der angenommene Auftrag wird beim Auslesen vor der Berechnung übersprungen. |
| 3 · Queue voll | HTTP 503 mit expliziter Abweisung und passender ID. | Der Auftrag wurde nicht aufgenommen. |
| 4 · Platz wieder verfügbar | Vollständiger HTTP-200-Body. | Der Auftrag wurde nach dem Auslesen des abgebrochenen Eintrags berechnet. |

**Ergebnis:** Fünf frische Serverprozesse lieferten dieselbe Vier-ID-Bilanz: zwei vollständige erfolgreiche Antworten, eine ausdrückliche HTTP-Abweisung und ein angenommener, vor der Berechnung abgebrochener Auftrag. Die Reihenfolge folgt beobachtbaren Zuständen, nicht den Wartezeiten zwischen Abfragen. Das Zehn-Sekunden-Limit beendet einen hängenden Prüflauf. Die lokalen Zustands- und Freigabe-Endpunkte sind Prüfwerkzeuge für synthetische IDs, keine Schnittstellen für einen Produktivdienst.

**Warum das zählt:** Eine fehlende Client-Antwort allein unterscheidet weder volle Queue noch Abbruch nach Aufnahme; dafür braucht es eine korrelierbare Rückmeldung oder einen eigenen serverseitigen Beleg. Die Probe erfasst noch keinen Abbruch während der eigentlichen Modellrechnung, keine Latenzverteilung und keine reale Last. Der nächste Messschritt ersetzt die fiktive Berechnung durch denselben ML.NET-Klassifikator und verwendet den oben beschriebenen Takt- und Zeitvertrag.

Quellen für die Transportgrenze: [Microsoft Learn: Kestrel-Endpunkte und dynamische Ports](https://learn.microsoft.com/aspnet/core/fundamentals/servers/kestrel/endpoints#dynamic-port-binding), [`HttpContext.RequestAborted`](https://learn.microsoft.com/aspnet/core/fundamentals/use-http-context#requestaborted), [Python 3.12: Asyncio-Streams](https://docs.python.org/3.12/library/asyncio-stream.html).

## Zwei echte Vorhersagen über HTTP gegen die CLI geprüft

**Fakten und eigener Lauf, 10.12.2026:** [Der Loopback-Endpunkt](../../beispiele/mlnet-http-labor/ModellTransport.cs) lädt jetzt das trainierte ML.NET-5.0.0-Modell aus dem bestehenden Labor. Vor dem Start prüft er, ob Modell-Hash, Schema und Entscheidungsschwelle zum Vertrag passen. Ein einzelner Worker verwendet nach einem Aufwärmaufruf denselben `PredictionEngine` für die beiden festen Eingaben der CLI. [Der Python-Client](../../beispiele/mlnet-http-labor/modell-transport.py) liest die vollständige HTTP-Antwort und vergleicht ID, Hash, Schwelle, gerundeten Score und Entscheidung mit der CLI bzw. den lokalen Artefakten. Nur synthetische Eingaben, keine produktiven Daten.

```bash
# Im Hauptordner des Repositories, mit .NET 10 und Python 3.12:
dotnet restore beispiele/mlnet-klassifikation --locked-mode
dotnet run --project beispiele/mlnet-klassifikation -c Release --no-restore -- trainieren /tmp/mlnet-http-modell
dotnet run --project beispiele/mlnet-klassifikation -c Release --no-build -- vorhersagen /tmp/mlnet-http-modell > /tmp/mlnet-cli.txt
dotnet run --file beispiele/mlnet-http-labor/ModellTransport.cs -- /tmp/mlnet-http-modell
# Zweites Terminal: PORT durch den tatsächlich ausgegebenen Port ersetzen.
python3 beispiele/mlnet-http-labor/modell-transport.py http://127.0.0.1:PORT /tmp/mlnet-http-modell /tmp/mlnet-cli.txt
```

Der Artefaktordner muss für das Training neu sein; die CLI überschreibt kein vorhandenes Modell. Unter Linux x64 mit SDK 10.0.404 und Python 3.12.16 stimmten in zwei frisch gestarteten Serverprozessen jeweils beide Antworten mit derselben lokalen CLI überein. Bei Schwelle 0,25 ergab Eingabe 1 rund 0,013 ohne Prüfhinweis, Eingabe 2 rund 0,767 mit Prüfhinweis. Eine absichtlich geänderte SHA-256-Angabe ließ den Server vor dem Binden des Ports abbrechen.

**Einordnung:** Die erste vollständige HTTP-Antwort dauerte in diesen beiden Läufen rund 73–74 ms, die zweite rund 1,8–2,8 ms; `Predict` lag separat bei rund 0,015–0,056 ms. Das sind vier Einzelbeobachtungen, keine Latenzverteilung. Der erste Modellaufruf war bereits vor dem Start des HTTP-Servers warmgelaufen. Daraus folgt nur, dass hier selbst bei warmem Modell mehr Zeit im gesamten Dienstpfad als in `Predict` anfiel. Die Differenz lässt sich damit noch nicht auf HTTP, Serialisierung, Laufzeit oder Betriebssystem aufteilen. `bisPredictMs` umfasst die Wartezeit und die lokale Eingabevorbereitung ab Erzeugung des Auftrags; es ist keine reine Queue-Metrik. Client- und Serverdauer stammen aus ihren jeweiligen monotonen Uhren; absolute Zeitstempel werden nicht verglichen.

**Nächster Versuch:** Den bereits beschriebenen offenen Solltakt anwenden und Start-/Abbruch-/Abweisungsbilanz je ID mit dem echten Modell prüfen. Erst dann Verteilungen nach Ankunftsrate und Last berichten. Einen nicht threadsicheren [PredictionEngine](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.predictionengine-2?view=ml-dotnet) nicht für parallele HTTP-Requests direkt freigeben. Die hier benutzte Ein-Worker-Anordnung ist eine Laborentscheidung, keine Produktionsvorgabe. Die Trennung von Qualität und Latenz folgt dem [Handbuch zur Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md); der CLI-Vergleich belegt Auslieferung für zwei feste Eingaben, keine neue Bewertung der Modellqualität.
