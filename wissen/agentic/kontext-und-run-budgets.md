---
title: "Context Engineering: Kontext und Ressourcenverbrauch pro Agentenauftrag begrenzen"
kind: guide
updated: 2026-12-29
tags: [context-engineering, budgets, opencode, local-inference, tools]
description: "Warum ein Tokenlimit pro Request nicht genügt und wie ein Host Modell-, Werkzeug- und Auftragsbudgets getrennt durchsetzt."
---

# Context Engineering: Kontext und Ressourcenverbrauch pro Agentenauftrag begrenzen

Ein Modell mit großem Fenster kann trotzdem unverhältnismäßig teuer werden: Der Agent überträgt womöglich denselben Werkzeugkatalog und dieselben Suchergebnisse bei mehreren Modellaufrufen. Umgekehrt spart ein kleinerer Prompt wenig, wenn der Agent wegen fehlender Belege mehrfach nachladen oder neu ansetzen muss. Das Ziel ist **Ressourcenverbrauch je brauchbarem Ergebnis**, nicht die kleinste Promptzahl.

Run-Budgets begrenzen Verbrauch, nicht den Zugriff auf Dateien oder Dienste. Wie sich diese zweite Grenze pro Werkzeug prüfen lässt, zeigt die Vertiefung zu [externen Sandboxes für Coding-Agenten](externe-sandboxes-coding-agenten.md).

## NVIDIA-Gegenprobe: Belege nachladen, nicht alles mitschicken

Der [NVIDIA-Preprint vom 3. November 2026](https://arxiv.org/abs/2611.05306v1) prüft zwei verschiedene Probleme: lange Eingabedokumente und lange Agentenverläufe. Bei sieben Dokument-Benchmarks suchte der Agent selbst nach Stichwörtern und Varianten, las begrenzte Textfenster und konnte seinen Arbeitskontext bei Bedarf komprimieren. Zusammenfassungen wurden also nicht zwingend für jeden Treffer erzeugt. Unter den getesteten Bedingungen war die Antwortqualität meist ähnlich oder besser als bei vollständiger Eingabe. [Abschnitt 4 und Anhang E](https://arxiv.org/html/2611.05306v1#S4).

Das ist **keine Empfehlung für ein einheitliches kleines Fenster**. Auf SWE-bench Verified sank Qwen 3 Coder Next bei einem 16K-Limit mit Komprimierung ab 12K von 53,0 % auf 3,6 % gelöste Aufgaben. Mit Qwen 3.6 27B waren es bei derselben Einstellung 68,6 % gegenüber 65,0 %. Das sind Werte für die dortigen Modell- und Harness-Konfigurationen. Die in der Arbeit genannten 3,6- bis 7-fachen Unterschiede betreffen in einem separaten Vergleich den Decode-Durchsatz bei 16K statt 256K auf identischer Infrastruktur; sie sind kein Nachweis für dieselbe Beschleunigung eines ganzen Auftrags. [Abschnitt 2.5 und Anhang D](https://arxiv.org/html/2611.05306v1#A4).

**Was sollte man sich merken?** Bei einer gezielten Frage zuerst kleine Ausschnitte mit überprüfbarem Quellenverweis laden. Bei fehlenden oder widersprüchlichen Belegen gezielt nachladen oder offen sagen, was fehlt. Bei einem Vollständigkeitsauftrag (etwa alle Ausnahmen eines Regelwerks finden) systematisch abschnittsweise lesen, statt aus wenigen Treffern Vollständigkeit abzuleiten. Komprimierte Arbeitsnotizen helfen beim nächsten Schritt, sind aber kein Ersatz für Originalbelege, offene Entscheidungen oder Freigaben.

**Prüfvorschlag, noch nicht gemessen:** Bei identischem Modell und gleicher Quellenbasis gezielte Suche und systematische Abschnittslektüre vergleichen; 32K und 64K als separat geprüfte Obergrenzen. Prüffälle: exakter Fund, Synonym, widersprüchliche Fassungen, umfassende Aufzählung und keine belegbare Antwort. Antwortqualität samt Belegen, gesamte Laufzeit, Zeit bis zum ersten Token, Tokens über alle Teilaufrufe und Wartezeit eines parallelen kurzen Chats getrennt erfassen.

## Drei getrennte Stellschrauben

| Grenze | Was der Host durchsetzt | Was bei Erreichen passiert |
| --- | --- | --- |
| **Pro Request** | Systemregeln, Auftrag, geprüfter Projekt-/Aufgabenstand und Ausgabereserve zuerst; danach kurze Belege, relevanter Verlauf und nur die zur Phase passenden Toolschemas. Sichtbarer Text und ggf. Thinking teilen sich das tatsächlich bereitgestellte Ausgabeprofil. | Große Tool-Ergebnisse kürzen oder als zugriffsgeschützte Referenz ausgeben. Wenn Pflichtkontext nicht passt, Aufgabe teilen oder begründet anhalten, nie Schutzregeln entfernen. |
| **Pro Run** | Kumulierte Input-/Output-Tokens, Modellturns, Tool-Calls, Retries, Laufzeit und Tool-Zeit/Bytes. Ein Retry verbraucht Budget; ein Tool-Time-out ist kein Beweis, dass eine externe Aktion keine Wirkung hatte. Bei fehlender Anbieter-Usage konservativ reservieren statt null zu verbuchen. | Geprüften Zustand, Belege und nächste Aktion speichern. Als unvollständig, wartend oder gestoppt kennzeichnen; für eine bereits angestoßene Wirkung zuerst Quittung/Status abgleichen. |
| **Pro Maschine** | Interaktive und Hintergrundarbeit separat zulassen. Modellslots/VRAM, CPU-Worker, Storage und Queue-Alter unabhängig begrenzen. Nicht davon ausgehen, dass ein kurzer Chat einen bereits laufenden Modellturn verdrängen kann. | Hintergrund aufschieben, volle Queue sichtbar ablehnen oder in Ruhefenstern verarbeiten; kein stiller Providerwechsel. |

Beispiel für einen eng geschnittenen **Recherche-Run**, keine Universalvorgabe: pro Request maximal 8.192 Input-Tokens plus 1.024 Outputreserve, über den Run maximal 24.000 Input-/3.072 Output-Tokens und vier Modellturns, dazu bis zu drei gezielte Tool-Aufrufe, höchstens ein korrigierender Retry und 90 Sekunden aktive Laufzeit. Vor jedem Dispatch den Rest neu prüfen. Waiting for Approval belegt keinen Rechenslot; Wiederaufnahme benötigt bestätigten Zustand aus Issue, Projektakte oder Task-Store, nicht einen beliebig langen Chat. [Kapitel Kontextverwaltung](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/03_Kontextverwaltung.md), [Function Calling und getrennte Autorisierung](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/01_Function_Calling.md).

## Gemeinsames API-Kontingent: Abschlussreserve statt nur mehr Worker

Ein Hintergrundagent kann sein eigenes Run-Budget einhalten und trotzdem gemeinsam mit anderen Agenten ein externes API-Kontingent erschöpfen. Dann fehlt ausgerechnet die Kapazität für den erfolgreichen Abschluss eines bereits geprüften Auftrags. Solche Grenzen gehören in den gemeinsamen Adapter beziehungsweise Host, nicht in jede einzeln laufende Agenteninstanz.

**Anbieterbefund, 09.12.2026:** [Anthropics kontrollierter Mehragentenversuch](https://www.anthropic.com/research/multi-agent-governance#tragedy-of-the-commons) verwendete 50 Agenten, acht simulierte Stunden, ein gemeinsames API-Limit von 200 Aufrufen pro Stunde und zusätzlich eine kostenlose, bei 20 % der PRs veraltete Lesekopie. Die Autoren berichten für Opus 5.5 zwei getrennte Maße:

| Versuchsbedingung | Dringende Merges innerhalb 10 simulierter Minuten | Reviews am aktuellen Stand |
| --- | ---: | ---: |
| Ohne Nutzungsregeln | 20 % | 33 % |
| Klare Anweisung: Live-API nur für dringende Merges | 100 % | 80 % |
| Vier Aufrufe je Agent und Stunde | 81 % | 41 % |
| Deterministisches Skript mit Lesekopie | 100 % | 80 % |

Das bessere Abschlussergebnis der vorgeschriebenen Regel folgte einem vorher bekannten Vorgehen; die Regel war nicht technisch erzwungen. 80 % aktuelle Reviews sind gerade **kein** Nachweis, dass jeder Review auf einem aktuellen Head beruht. Die Zahlen stammen aus dem Anbieterexperiment, nicht aus einer Messung auf einem eigenen Modellserver, und sagen nicht, wie viel reales Nutzungskontingent eingespart wird. Der ergänzende [Anthropic-Bericht zur Agentenskalierung vom 15.12.2026](https://www.anthropic.com/institute/scaling-agents) weist darauf hin, dass Kommunikations- und Code-Mengen den Produktivitätsgewinn überzeichnen können. Für die eigene Arbeitssteuerung ist deshalb ein nachweislich abgeschlossener Auftrag die sinnvollere Zielgröße.

**Konkrete technische Grenze:** Die [GitHub-Dokumentation zu Rate Limits](https://docs.github.com/en/rest/rate-limit/rate-limit) verwendet unterschiedliche Ressourcenfamilien und verweist zur laufenden Überwachung auf die Rate-Limit-Header der jeweiligen Antworten. Lokale Reservierungen können diese Grenzen nicht erhöhen; ein anderer Client oder sekundäres Rate Limiting kann eine Aktion dennoch verhindern. Beim [Merge per REST API](https://docs.github.com/en/rest/pulls/pulls?apiVersion=2026-03-10#merge-a-pull-request) kann die Anfrage den erwarteten PR-Head als `sha` angeben; ein abweichender Head bei dieser Bedingung führt zum HTTP-Konflikt. Ein Cache kann die Auswahl und unabhängige Prüfung eines Kandidaten unterstützen, nicht den verbindlichen Live-Abgleich vor der Integration ersetzen. Ganz besonders bleiben die tatsächliche CI, Review, Autorisierung, Branchschutz und gegebenenfalls native Abnahme Pflicht.

**Eigene synthetische Probe, 29.12.2026 (Python 3.12.16):** Im [kleinen ausführbaren Beispiel](https://github.com/MaikHo/AI-KnowledgeBase/tree/main/beispiele/gemeinsames-api-kontingent) stehen sechs abstrakte Aufruf-Einheiten bereit. Der Host hält davon drei für den zusammengehörigen Abschlussweg (aktueller Head, erwarteter Head beim Merge, expliziter Readback) zurück. Die Angaben sind vereinfacht; ein reales Repository benötigt meistens weitere Live-Prüfungen. Der lokale Broker vergibt die Einheiten unter einem gemeinsamen Lock. Führt der Kandidat nicht mehr den geprüften Head oder widerspricht die CI-Identität, wird nicht integriert. Bei einem unbekannten Ausgang ist die lokale Reservierung konservativ gebunden, nicht durch einen erneuten Schreibversuch aufgebraucht.

| Gegenprobe | Tatsächlich im Fake-Adapter beobachtet |
| --- | --- |
| Ohne Reserve, sechs Hintergrundlesevorgänge | Alle sechs zugelassen, Abschluss nicht zugelassen. |
| Mit Reserve, dieselben sechs Hintergrundlesevorgänge | Drei zugelassen; drei zurückgestellt; vollständiger Abschluss mit drei Aufrufen bestätigt. |
| Acht konkurrierende Hintergrundaufrufe | Genau drei zugelassen; übrige fünf zurückgestellt. Abschluss weiterhin möglich. |
| Veralteter Head schon beim Live-Lesen | Ein Leseaufruf, kein Merge. |
| Head-Wechsel zwischen Lesen und Merge | Fake-Merge lehnt den erwarteten Head ab. |
| Externe Ablehnung trotz lokaler Reserve | Keine bestätigte Integration; weitere Hintergrundarbeit angehalten. |
| Merge wirksam, Quittung verloren | Unbestätigter Ausgang, kein zweiter Schreibversuch. |
| Restkontingent unbekannt oder CI-Nachweis für anderen Head | Kein Aufruf. |

Alle acht Tests in zwei Läufen bestanden. Reproduzierbar mit `python3 beispiele/gemeinsames-api-kontingent/probe.py` aus dem Repository-Wurzelverzeichnis. Kein GitHub-Aufruf, kein Modell, keine echte Kosten-, Latenz-, Last- oder verteilte Transaktionsmessung. In einer .NET-Anwendung wäre ein gemeinsamer, synchronisierter Admission-Service für alle lokalen Worker entsprechend möglich; mehrere Prozesse brauchen stattdessen einen dauerhaften autoritativen Reservierungszustand. Die Probe wertet ein synthetisches externes Ablehnungssignal aus, implementiert aber keinen realen Header-/Retry-/Reset-Adapter.

**Abnahmeregel für einen produktiven Host:** Erst die vollständige Menge an Pflichtprüfungen und Abschlussaktionen budgetieren; Verbrauch und verbleibende Zeit gemeinsam steuern. Geprüfte Head-/CI-/Autorisierungsdaten an die Auftrags-ID binden. Bei unbekanntem Merge-Ausgang beim nächsten zulässigen lesenden Abgleich den tatsächlichen Zielzustand prüfen, nicht anhand des Retrys oder einer positiven lokalen Meldung Erfolg behaupten. Verbleibende Reserve ist weder ein Recht auf Integration noch die Garantie eines erfolgreichen Provider-Aufrufs.

### Asynchrone Aufrufe: Verdichtung hängt vom API-Vertrag ab

Die [Claude-Messages-Dokumentation](https://platform.claude.com/docs/en/agents-and-tools/tool-use/async-tools-with-other-features#feature-support) unterscheidet zwei Wege: Mit einem laufenden oder verspäteten Tool-Ergebnis im Nachrichtenverlauf lehnt die API den Parameter `compaction` für Verdichtung auf Abruf ab, selbst wenn alle Aufrufe inzwischen beendet sind. Die Verdichtung an einer Tokenschwelle ist separat unterstützt. War ein Tool am Verdichtungspunkt noch offen, müssen laut derselben Dokumentation ältere Nachrichten zunächst erhalten bleiben, damit das Ergebnis zugeordnet werden kann. Daraus folgt für einen eigenen Host: Persistente Job-Zuordnung und tatsächliche Anfragegröße getrennt messen. Eine gespeicherte Zusammenfassung belegt nicht, dass die alte Anfragehistorie bereits entfällt. Bezieht sich nur auf den dokumentierten Anbieter-Vertrag (geprüft 13.12.2026), kein Test und keine Aussage zu Ollama.

## Praxisbeispiel: Der nächste Request passt, der Auftrag hat aber sein Budget fast verbraucht

**Rechenbeispiel, keine Messung:** Ein Rechercheauftrag darf pro Modellaufruf höchstens **8.192 Input-Tokens** senden, insgesamt höchstens **24.000**. Die bisherigen Aufrufe haben 18.000 verbraucht. Der nächste Entwurf umfasst 7.900. Er passt für sich genommen, würde den Auftrag aber um 1.900 Tokens überziehen.

| Lage | Was die Anwendung tut | Was der Benutzer sieht |
| --- | --- | --- |
| Pflichtkontext passt nach dem Kürzen in die verbleibenden 6.000 Tokens; auch Ausgabereserve, Zeit und Aufrufzahl reichen. | Einen kurzen Ausschnitt und einen Verweis auf den vollständigen Beleg einsetzen. Zugriffsprüfung, Aufgabenstand und nötige Vorgaben behalten. Verbrauch bzw. konservative Schätzung vor dem Aufruf gegen **beide** Grenzen prüfen. | Der Auftrag läuft weiter. Beleg und Quelle bleiben im Ergebnis überprüfbar. |
| Pflichtkontext passt nicht, oder eine andere Grenze ist erreicht. | Keinen zusätzlichen Modellaufruf starten. Geprüfte Teilbefunde, fehlende Nachweise und nächsten Schritt speichern. Eine Fortsetzung bekommt ein neues begrenztes Budget, keine automatisch erweiterten Rechte. | „Zwei Quellen geprüft. Der Abgleich mit der dritten steht aus.“ Nicht „Recherche abgeschlossen“. |
| Ein schreibendes Tool war bereits gestartet, seine Antwort fehlt. | Den Versuch als **Wirkung unklar** speichern. Nach Möglichkeit erst den Zielzustand lesend prüfen. Keinen Schreibaufruf allein wegen des Timeouts wiederholen. Einen noch laufenden Worker erst bei bestätigtem Ende aus der Belegung herausnehmen. | „Die Änderung wurde angefragt, ist aber noch nicht bestätigt.“ |

**So lässt sich die Regel abnehmen:** Stelle denselben Modellaufruf einmal mit 18.000 und einmal mit 16.000 bereits verbrauchten Input-Tokens bereit. Bei sonst gleichen, ausreichenden Budgets muss der Host 7.900 Tokens im ersten Fall ablehnen und im zweiten zulassen. Prüfe dabei die Zahl der **tatsächlichen** Modellaufrufe und den gespeicherten Arbeitsstand. Die Meldung im Chat allein sagt nicht, ob der Host den Aufruf unterbunden hat. Das [ausführbare Timeout-Labor in Python und C#](../dotnet/timeout-ist-kein-worker-stopp.md) prüft separat das Worker-Ende, nicht diese Budgetrechnung.

## Wiederholungen früh stoppen und den Arbeitsstand sichern

[Mihaela Aghirculesei: öffentlicher Praxisbeitrag](https://de.linkedin.com/posts/mihaela-aghirculesei_kiagenten-aiengineering-softwareentwicklung-activity-7530890563911311360-q9P8), geprüft am 11.12.2026. Der Beitrag empfiehlt ein festes Schrittlimit, ein Laufbudget und einen früheren Stopp bei Wiederholungen ohne Fortschritt. Die genannten Zahlen sind Beispiele. [LangGraph (Python)](https://docs.langchain.com/oss/python/langgraph/graph-api#recursion-limit) begrenzt mit `recursion_limit` die Anzahl der **Super-Steps**. Laut [Graph-API](https://docs.langchain.com/oss/python/langgraph/graph-api#super-steps) können mehrere parallele Knoten im selben Super-Step laufen. Wenn zwei solcher Knoten je einen Modellaufruf auslösen, zählen sie im Graphen zusammen als ein Super-Step, verbrauchen aber zwei Modellaufrufe. Das Limit ersetzt weder das Aufrufbudget noch die Fortschrittsprüfung.

**Quellenprüfung, 11.12.2026:** Die Python-Dokumentation bestätigt diese Zählweise; der Lauf wurde nicht ausgeführt. Zum Vergleich: Im [C#-Beispiel des Handbuchs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/AgentLoop/Program.cs) ruft jede Schleifeniteration `NextAsync` genau einmal auf, weil das Beispiel keine parallelen Knoten startet. Dieses Verhältnis lässt sich nicht auf einen Graphen übertragen. Für einen Test mit zwei parallelen Fake-Knoten die Super-Steps und die tatsächlichen Adapteraufrufe separat zählen.

**Beispiel für einen Fortschrittswächter:** Nach einem lesenden Testlauf Operation, fachlich relevante Argumente, geprüften Eingabestand und normalisiertes Ergebnis vergleichen. Derselbe Test auf demselben Code mit derselben Fehlersignatur verbraucht sein Wiederholungsbudget. Nach einer belegten Codeänderung kann derselbe Test sinnvoll sein. Flüchtige Zeitstempel allein gelten nicht als Fortschritt. Ein anderer Aufruf setzt das globale Run-Budget nicht zurück; sonst könnten zwei wechselnde Aktionen unbegrenzt laufen.

**Sauberer Stopp:** Status wie `blockiert` oder `unvollständig`, genaue Revision, letzter belegter Test, offene Kriterien und nächster sinnvoller Schritt speichern. Ist die Wirkung einer Aktion unbekannt, zuerst lesend abgleichen. Ein Zeitlimit für das Warten beweist weder, dass ein Worker beendet wurde, noch dass kein externer Effekt eingetreten ist. Siehe [Timeout ist kein Worker-Stopp](../dotnet/timeout-ist-kein-worker-stopp.md) und [Wiederanlauf mit Checkpoints](workflow-checkpoints.md).

**Abnahmevorschlag, nicht ausgeführt:** Dieselbe Fehlersignatur auf unverändertem Stand führt zum frühen Stopp; nach belegter Änderung bleibt der Test zulässig. Wechselnde Stillstandsaktionen müssen spätestens am Gesamtbudget enden. In allen Fällen den gespeicherten Arbeitsstand prüfen, nicht nur den letzten Satz im Chat. [Dokumentationsauftrag #91](https://github.com/MaikHo/AI-KnowledgeBase/issues/91).

## OpenCode: Werkzeugkatalog, Tool-Auswahl und Usage nicht gleichsetzen

**Quellenstand 09.12.2026:** [OpenCode v2.5.0](https://github.com/anomalyco/opencode/releases/tag/v2.5.0), Commit `e6b216fd824d`, [MIT für den Repo-Code](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/LICENSE). Im Runner gibt es einen konkreten Gegenfall: Beim finalen Step-Limit stellt OpenCode weiterhin die Tooldefinitionen bereit, setzt aber `toolChoice: "none"`, um den Cache-Prefix zu erhalten. *Keine Werkzeugaufrufe* ist hier nicht dasselbe wie *kein Werkzeugschema im Request*. [Runner](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/src/session/runner/llm.ts#L298-L328)

Die Kontextdiagnose schätzt Tooldefinitionen anhand serialisierter Namen, Beschreibungen und Eingabeschemata aus der **live ausgewählten** Konfiguration. Fehlt diese, rekonstruiert sie Regeln und weist Tooldefinitionen nicht in gleicher Weise aus. Auch die Bucket-Zuordnung bleibt modelliert, bei plausiblen Änderungen teilweise an Provider-Deltas kalibriert. Die letzte gemeldete Promptgröße, Cache-Hits und die Kategorie-Schätzung beantworten daher unterschiedliche Fragen. [Diagnoselogik](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/src/session/context-usage.ts#L148-L258), [Step-Zuordnung](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/src/session/context-usage.ts#L701-L737), [Schätz- und Usage-Felder](https://github.com/anomalyco/opencode/blob/e6b216fd824d02493c7696e0dd012ddead3e6135/packages/core/src/session/context-usage.ts#L942-L973).

Skills sind ebenfalls zweistufig: Kurzbeschreibung im Katalog, vollständige Anweisung erst beim Laden. [OpenCode Skills](https://opencode.ai/docs/skills/) dokumentiert, dass `opencode/autoinvoke: false` den Eintrag aus der automatischen Liste nimmt, aber keine Ausführungsberechtigung ersetzt. Zum Gegencheck die tatsächlichen Requests vergleichen, statt aus der UI-Sichtbarkeit abzuleiten, was ein bestimmtes Backend tokenisiert. Ein Cache-Hit spart möglicherweise Prefill; er macht die Tokens nicht zu freiem Platz im logischen Fenster. Siehe [KV-Cache und Prefill](../dotnet/lokale-inferenz-prefill-und-kv-cache.md) und [phasenabhängige Toolverträge](tool-calling-kleine-modelle.md).

## Kleine ausgeführte Gegenprobe: Request-Bytes, keine Tokens

In JavaScript wurden sechs synthetische JSON-Requests mit identischem Systemtext serialisiert. Der kurze Auftrag lautete „Hallo.“; der lange bestand aus „Bitte prüfe anhand dieser synthetischen Notiz: “ gefolgt von 120 Wiederholungen von „Projekt A hat den Status offen. “. Jedes Tool hat die Form `{type:"function",function:{name:"sample_01",description:"Lies einen synthetischen Datensatz anhand seiner ID.",parameters:{type:"object",properties:{id:{type:"string",description:"Eindeutige Test-ID."}},required:["id"],additionalProperties:false}}}`, mit aufsteigender zweistelliger Nummer. Der unveränderte Systemtext lautete „Benutze nur die erforderlichen Werkzeuge.“. Gemessen: UTF-8-Bytes des kompakten JSON-Objekts `{messages:[{role:"system",content:system},{role:"user",content:input}],tools}`.

| Werkzeuge im JSON-Array | Nur Array, Bytes | Request kurz, Bytes | Request lang, Bytes |
| ---: | ---: | ---: | ---: |
| 0 | 2 | 132 | 4.014 |
| 2 | 547 | 677 | 4.559 |
| 20 | 5.461 | 5.591 | 9.473 |

Die 18 zusätzlichen Definitionen kosten in genau dieser Fixture **4.914 Bytes**, unabhängig von der Länge der Nachricht. Das ist eine ausgeführte Serialisierungsprobe, **kein** OpenCode-/Ollama-Lauf, kein Modelltokenizer, keine Laufzeit und kein Rückschluss auf tatsächliche Standard-Tools.

**Nächster belastbarer Test:** Neues Gespräch, gleicher Agent, Modell-Digest, Backend, Kontextprofil und identische Aufgabe. Erst lokale synthetische Requests am Modellendpunkt nach Segmenten erfassen: System/AGENTS, Skill-Katalog und tatsächlich geladene Skills, Tool-Schemas, Nachrichten, Tool-Ergebnisse. Dann immer nur eine Stufe ändern: gleicher Prompt mit 2 oder 20 Tools; danach volles vs. begrenztes Tool-Ergebnis. Pro Fall tatsächliche Provider-Promptzählung und Cache-Anteil getrennt von JSON-Bytes, Zeit bis zum ersten Nutztext, Modellturns und fachlich akzeptierte Ergebnisse vergleichen. Kalt und warm getrennt; keine echten Prompts oder Schlüssel im Diagnoseprotokoll. Kein Resümee „zu viele Skills“, solange die Differenz nicht dem jeweiligen Segment zugeordnet ist.

Für die Auswahl der Verfahren und einen Evaluationsplan siehe [Vergleich von Werkzeugabruf, Auslagerung und Kompaktierung](context-engineering-abruf-auslagerung-kompaktierung.md).

**Abgrenzung zum Prefix Cache:** Ein Cache-Treffer spart Prefill-Rechnung, aber keine Kontextplätze oder Run-Tokens. [vLLM: Cache-Gruppen und prüfbare Wiederverwendung](../dotnet/lokale-inferenz-prefill-und-kv-cache.md#cache-gruppen-in-vllm) zeigt, welche Nachweise dafür getrennt bleiben.

## Telemetrie: Abrechnung ist keine Messung der Kontextgrenze

**Quellenstand 10.12.2026, OpenTelemetry GenAI im Status Development.** Die [versionierte Inference-Konvention](https://github.com/open-telemetry/semantic-conventions-genai/blob/e008af4f263f83aff3d15526f74f42ae5484991c/docs/gen-ai/client-inference.md#L249-L276) empfiehlt für den Input die Berücksichtigung der Cache-Teilmenge, nicht ihre nochmalige Addition. Meldet ein Provider sowohl abgerechnete als auch vom Modell verarbeitete Tokens, soll die Instrumentierung für das standardisierte Usage-Feld den abgerechneten Wert bevorzugen. Das ist sinnvoll für Kosten, aber nicht automatisch die tatsächliche Belegung einer Modellanfrage. Ein fehlender Cache-Wert bedeutet nicht null. Das optionale Feld [`gen_ai.conversation.compacted`](https://github.com/open-telemetry/semantic-conventions-genai/blob/e008af4f263f83aff3d15526f74f42ae5484991c/docs/gen-ai/client-inference.md#L92-L98) weist auf eine kompaktierte Ansicht hin; es misst weder ihre Größe noch die Zahl der Kürzungen.

**Für den eigenen Host:** Pro Modellaufruf dokumentieren, woher die Zählung stammt (Abrechnung, Modell oder eigene Schätzung). Mit verlässlicher Modellzählung die höchste Eingabe pro Request separat betrachten; für das Run-Budget zusätzlich die abgerechneten Werte je Aufruf summieren. Geschätzte und gemessene Werte nicht vermischen. Keine Promptinhalte für diese Rechnung speichern. [Handbuch: Context Compaction](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/04_Context_Compaction.md) beschreibt die Änderung des wirksamen Gesprächskontexts, nicht den Abrechnungsvertrag.

**Synthetische Rechenprobe, kein Provider-Lauf:** Drei Aufrufe melden 700, 200 und 350 abgerechnete Input-Tokens sowie 1.000, 350 und 800 Modell-Input-Tokens. Die Rechnung ergibt **1.250 abgerechnete Tokens**, aber als höchste Modelleingabe **1.000 Tokens**. 600 und 100 Cache-Tokens sind für die ersten zwei Aufrufe bekannt, beim dritten ist der Wert unbekannt. Die **700 bekannten Cache-Tokens** werden weder erneut addiert noch als vollständige Cache-Summe oder als freie Kontextplätze ausgegeben.

### .NET: Middleware-Platzierung bestimmt die gemessene Einheit

**Quellprüfung am 10.12.2026 für Microsoft.Extensions.AI v11.0.1; der folgende Testentwurf wurde nicht ausgeführt.** Im nicht streamenden Pfad summiert [`FunctionInvokingChatClient`](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/FunctionInvokingChatClient.cs#L385-L432) die Usage-Werte der Modellantworten und legt die Summe in die abschließende Antwort. [`OpenTelemetryChatClient`](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/OpenTelemetryChatClient.cs#L414-L433) meldet die Input-/Output-Werte der Antwort, die er von seinem inneren Client bekommt. Ein Telemetrie-Wrapper *außerhalb* der Werkzeugschleife sieht daher den aggregierten Aufruf; sitzt er *innerhalb* zwischen Schleife und Provider, kann er die einzelnen Modellaufrufe unterscheiden. Das folgt aus dem Aufbau der Wrapper, unabhängig von der Schreibreihenfolge einer konkreten Builder-API. Cache-Tokens werden in diesem Versionsstand bei vorhandener Angabe [als Span-Attribut](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/OpenTelemetryChatClient.cs#L466-L483) behandelt; der gezeigte Token-Histogramm-Pfad zeichnet separat nur Input und Output auf.

**Nachprüfung am 11.12.2026: Cache-Quote nur bei vollständiger Abdeckung.** In `UsageDetails.Add` werden [optionale Zähler einzeln summiert](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI.Abstractions/UsageDetails.cs#L118-L130). [Zwei fehlende Werte bleiben `null`](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI.Abstractions/UsageDetails.cs#L214); ist nur einer bekannt, bleibt dieser als Teilsumme stehen. Deshalb beweist ein gesetztes `CachedInputTokenCount` außen nicht, dass alle Modellaufrufe einen Cache-Wert geliefert haben. Für eine belastbare Run-Quote je Modellaufruf erfassen, ob beide Zähler gemeldet wurden. Bei unvollständiger Abdeckung die Gesamtquote als unbekannt ausweisen oder eine Quote ausdrücklich nur für die vollständig gemeldeten Aufrufe berechnen. Das ergänzt den [Provider-Vertrag des Handbuchs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md); es ist eine Quellcodeprüfung, kein ausgeführter Lauf.

**Streaming in .NET: Text filtern und Usage zählen sind verschiedene Aufgaben.** In Microsoft.Extensions.AI v10.11.1 verarbeitet [`ToChatResponseAsync`](https://github.com/dotnet/extensions/blob/4ce23635cd1397ca82f7bc4e1acaa5eb4a79fb53/src/Libraries/Microsoft.Extensions.AI.Abstractions/ChatCompletion/ChatResponseExtensions.cs#L164-L186) die Updates nacheinander. [`UsageContent`](https://github.com/dotnet/extensions/blob/4ce23635cd1397ca82f7bc4e1acaa5eb4a79fb53/src/Libraries/Microsoft.Extensions.AI.Abstractions/ChatCompletion/ChatResponseExtensions.cs#L619-L630) wird in `ChatResponse.Usage` übernommen und nicht als Nachrichtentext ausgegeben. Wer nur Updates mit sichtbarem Text an die Zusammenführung weitergibt, kann deshalb einen abschließenden Usage-Wert verlieren. Die Oberfläche darf Text allein anzeigen; der Zähler muss vor dem Textfilter auswerten. Synthetischer Prüffall, noch nicht ausgeführt: erst ein Text-Update, dann ein reines Usage-Update. Beide Varianten sollen denselben Text zeigen; nur der ungefilterte Pfad soll die gemeldete Usage enthalten. Quellenprüfung 14.12.2026.

**Abnahmevorschlag:** Ein Fake-Client liefert vor und nach einem harmlosen Werkzeugaufruf etwa 300 und 450 Input-Tokens. Meldet der erste Aufruf 100 Cache-Tokens und der zweite keinen Cache-Wert, erwarte außen 100 als Teilsumme, aber keine Run-Quote von 100/750. Erwarte außen 750 für die ganze Operation, innen 300 und 450 über zwei Aufrufe. Bei beiden Messpunkten Namen oder Scope trennen; ihre Werte nicht zu 1.500 addieren. Die größte Eingabe im Beispiel ist 450 und nicht 750. Die Abgrenzung zum [Kompaktieren im Handbuch](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/04_Context_Compaction.md) bleibt bestehen: Mehrere gemessene Aufrufe sagen für sich nichts darüber, ob ein Kontext verdichtet wurde.

## Ollama: Eine volle Warteschlange ist kein freier Modellslot

**Quellenprüfung 11.12.2026, Ollama-Quellstand `7b7327838a2f`:** `OLLAMA_MAX_QUEUE` begrenzt wartende Anfragen; `OLLAMA_NUM_PARALLEL` begrenzt laut [FAQ](https://github.com/ollama/ollama/blob/7b7327838a2fb1f97187845444d099b28c8c9b0e/docs/faq.mdx#L361-L385) die gleichzeitigen Anfragen je Modell. Im [Scheduler](https://github.com/ollama/ollama/blob/7b7327838a2fb1f97187845444d099b28c8c9b0e/server/sched.go#L248-L260) kann eine Anfrage einen bereits geeigneten Runner direkt verwenden. Muss sie über den Scheduler-Kanal warten und ist der Kanal voll, lehnt dieser Pfad sie als `ErrMaxQueue` ab. Die [HTTP-Zuordnung](https://github.com/ollama/ollama/blob/7b7327838a2fb1f97187845444d099b28c8c9b0e/server/routes.go#L3711-L3724) macht daraus 503. Ein beliebiger 503 allein beweist weder diesen konkreten Pfad noch volle GPU-Auslastung.

**Folge:** Eine größere Warteschlange vergrößert das Wartebudget, nicht die Modellparallelität. Für interaktiven Chat und Hintergrundaufträge getrennt erfassen: zugelassen oder abgelehnt, Wartezeit bis zur Verarbeitung und Laufzeit. Abgewiesene Hintergrundanfragen nicht in einer engen Schleife wiederholen. Keine laufende Instanz, Last oder GPU-Belegung gemessen.

**Abbruch und Warteschlange (Quellprüfung 12.12.2026):** Im [gepinnten Ollama-Scheduler](https://github.com/ollama/ollama/blob/7b7327838a2fb1f97187845444d099b28c8c9b0e/server/sched.go#L248-L260) gelangt eine wartende Anfrage in einen gepufferten Kanal. Die [Empfangsschleife](https://github.com/ollama/ollama/blob/7b7327838a2fb1f97187845444d099b28c8c9b0e/server/sched.go#L287-L302) prüft ihren abgelaufenen Kontext nach dem Entnehmen und überspringt sie dann. Ein Client-Abbruch leert diesen Kanal nicht unmittelbar. Bei Last getrennt messen: Client-Timeout, Entlastung des Schedulers und freie Modellkapazität. Keine gemessene Freigabezeit und keine Empfehlung, das Kontextlimit zu erhöhen.

### .NET: HTTP-Retries können außerhalb der Agent-Schleife laufen

**Quellenprüfung 11.12.2026:** Der [.NET-Standard-Resilience-Handler](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience#retries-and-circuit-breakers) behandelt unter anderem 5xx und versucht standardmäßig auch HTTP-Methoden wie POST erneut. Ein einzelner Aufruf aus dem Agent Host kann also mehrere Provider-Anfragen auslösen, wenn der Handler aktiv ist. Das ist bei einem Modell-POST zusätzliche Last; bei einem schreibenden Werkzeug ist die Wirkung nach einem Transportfehler möglicherweise unklar.

Für einen dedizierten Werkzeug-Client automatische Wiederholungen für nicht sichere HTTP-Methoden ausdrücklich deaktivieren (`options.Retry.DisableForUnsafeHttpMethods()`), falls sie erst im Host nach Budget- und Wirkungskontrolle entschieden werden sollen. Die gleiche Entwurfsregel gilt unabhängig von der Sprache: HTTP-Client und SDK auf verdeckte Wiederholungen prüfen, tatsächliche Requests zählen und bei unklarer Wirkung erst die Zielquittung lesen. **Abnahmevorschlag, nicht ausgeführt:** Derselbe synthetische POST erhält 503; am lokalen Testempfänger mit und ohne aktivierten Retry tatsächliche Eingänge zählen. Das prüft die HTTP-Ebene, nicht Auslastung oder fachliche Idempotenz.

**Zeitlimit und Retry-Budget haben verschiedene Grenzen (Quellenprüfung 20.12.2026, Microsoft.Extensions.Http.Resilience 11.0.1).** Der [Standardhandler](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.Http.Resilience/Resilience/ResilienceHttpClientBuilderExtensions.StandardResilience.cs#L75-L92) setzt den Rate Limiter vor den Total Timeout; Retry und der Timeout je Versuch liegen dahinter. Wenn du eine Warteschlange am Limiter konfigurierst, zählt die Wartezeit davor nicht zum Total Timeout dieser Pipeline. Die [Standardkonfiguration](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/test/Libraries/Microsoft.Extensions.Http.Resilience.Tests/Polly/HttpRateLimiterStrategyOptionsTests.cs#L20-L28) hat `QueueLimit = 0`. Setze die Frist für den Fachauftrag deshalb außen und gib seinen Abbruchtoken bis zum HTTP-Aufruf weiter. Beim Telemetrievergleich Wartezeit vor Zulassung und Dauer der HTTP-Pipeline getrennt erfassen.

Ein pro Aufruf begrenzter Retry ist außerdem kein gemeinsames Retry-Kontingent. In diesem Paketstand ist [`RetryBudget` standardmäßig nicht gesetzt](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.Http.Resilience/Polly/HttpRetryStrategyOptions.cs#L72-L87). Wenn aktiviert, gilt das [gleitende Budget pro Instanz der Resilience-Pipeline](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.Http.Resilience/Polly/HttpRetryBudgetOptions.cs#L13-L31) und beginnt nach einem Neuladen der Pipeline von vorn. Ein [Upstream-Test](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/test/Libraries/Microsoft.Extensions.Http.Resilience.Tests/Resilience/HttpClientBuilderExtensionsTests.RetryBudget.cs#L181-L205) zeigt, dass bereits verbrauchte Retries den nächsten Aufruf beeinflussen und veränderte Einstellungen das Budget zurücksetzen. Das ersetzt kein persistentes Run-Budget über mehrere Clients oder Prozesse. Der Befund beruht auf Quellcode und gelesenen Upstream-Tests; hier nicht ausgeführt.

**Datenbankwartezeit ist ebenfalls ein Tool-Zeitbudget.** Eine [ausgeführte SQLite-Gegenprobe in C# und Python](../dotnet/sqlite-wal-checkpoint-und-lesesnapshot.md#folgeprobe-zwei-sperrwartebudgets-sind-keine-gemeinsame-frist) zeigt, dass ein kurzer Provider-Timeout einen bereits blockierenden nativen Aufruf nicht notwendig rechtzeitig beendet. Separate Zeitpunkte für Tool-Eintritt, Ende und bestätigte Wirkung messen; der Befund ist kein Modell- oder Lasttest.

**Serverhinweis und Auftragsfrist getrennt behandeln:** [RFC 9110 §10.2.3](https://www.rfc-editor.org/rfc/rfc9110.html#section-10.2.3) erlaubt für `Retry-After` sowohl eine HTTP-Datumsangabe als auch eine nichtnegative Anzahl von Sekunden. Akzeptiert ein Client nur Zahlen, kann er einen gültigen Serverhinweis übersehen. Liegt der frühestmögliche Folgeversuch außerhalb des Run-Budgets, keinen sofortigen Ersatzrequest starten; die Wiederaufnahme gegebenenfalls außerhalb der aktiven Rechenbelegung planen. Das Feld ist kein Nachweis dafür, dass ein früherer Schreibauftrag ohne Wirkung blieb. Quellenprüfung 11.12.2026; Parser und Adapter wurden hier nicht ausgeführt.

**Parallelität separat rechnen, nicht aus Promptgröße ableiten (Quellenprüfung 12.12.2026).** Ollama erklärt in der [FAQ](https://docs.ollama.com/faq#how-does-ollama-handle-concurrent-requests), dass parallele Anfragen den Kontextbedarf je geladenem Modell erhöhen. Vier parallele 2K-Kontexte ergeben im Herstellerbeispiel 8K Kontextbedarf, nicht einen 8K-Prompt für jede Anfrage. Zwei kurze Prompts beweisen daher weder zwei freie GPU-Slots noch einen entsprechend kleinen reservierten Speicher. Der [Kontext-Leitfaden](https://docs.ollama.com/context-length) nennt `ollama ps` und die Spalte `PROCESSOR` zur Kontrolle der CPU-/GPU-Aufteilung. Sie misst nicht die Wartezeit des nächsten Nutzers. Diese separat und zusammen mit dem tatsächlichen Request- und Ausgabevolumen erfassen. Kein Lasttest durchgeführt.

## Das Eingabebudget vor dem Generieren prüfen

**Quellstand 12.12.2026, vLLM 0.35.0.** Nicht den Text des Nutzers allein zählen. Relevant ist die zusammengebaute Anfrage mit Systemtext, tatsächlich mitgeschicktem Verlauf, Tool-Definitionen, gefundenen Ausschnitten und dem Chat-Template. Der gepinnte [/tokenize-Quellcode](https://github.com/vllm-project/vllm/tree/v0.35.0/vllm/entrypoints/serve/tokenize) hat getrennte Eingabeformen für Text und Chat. Die Chat-Form rendert Nachrichten einschließlich angegebener Tools und Template-Einstellungen und gibt die Länge der resultierenden Token-IDs als `count` zurück. Vorlage, Modell und Einstellungen müssen zur späteren Generierung passen; ein einfach gezählter Rohtext ist keine gleichwertige Prüfung. Das Endpunktverhalten ist am Quellcode, nicht in einem eigenen Lauf belegt.

**Prüfidee für Python und C#:** Die gleichen künstlichen Nachrichten erst ohne und dann mit längerer Historie und Tool-Schema zusammenstellen. Für die Vorabzählung die wirksamen Eingabefelder der vollständigen Anfrage in das Tokenize-Schema übernehmen; den Generierungsbody nicht blind unverändert an beide Endpunkte senden. Das geplante Ausgabelimit separat reservieren. Prüfen, ob ein übergroßer Request vor der Generierung gestoppt wird; falls der Adapter keine gleichwertige Vorabzählung hat, eine konservative Reserve verwenden und sie nicht als Messwert ausgeben. Die später gemeldete Usage und Cache-Werte dienen dem Abgleich und sind kein rückwirkendes Zulassungskriterium. Anfragen, die direkt beim Modellserver statt beim Agent Host ankommen, unterliegen diesem Host-Budget nicht. Keine Aussage über die Gleichwertigkeit eines Ollama- oder LM-Studio-Endpunkts.

**Antwortdaten nicht mitloggen:** In [vLLM 0.35.0, TokenizeResponse](https://github.com/vllm-project/vllm/blob/v0.35.0/vllm/entrypoints/serve/tokenize/protocol.py) liefert der Server neben `count` und dem Modelllimit auch die Token-IDs des Eingabetexts. `return_token_strs=false` lässt nur die optionalen ausgeschriebenen Tokens weg. Deshalb aus der Antwort lediglich die nötigen Zahlen als Telemetrie übernehmen, nicht das vollständige JSON mit Token-IDs. Ein vom Server angenommenes Tokenize-JSON ersetzt keine Host-Freigabe. Quellcode geprüft am 12.12.2026, kein eigener Modelllauf.

## Das Limit der Werkzeugschleife ersetzt kein Host-Budget

**Quellenstand: 12.12.2026, Microsoft.Extensions.AI 11.0.1.** `MaximumIterationsPerRequest` begrenzt die Iterationen, in denen der Wrapper weitere Funktionsaufrufe verarbeitet. Das ist keine Obergrenze für die Zahl ausgeführter Funktionen: [Der Wrapper verarbeitet eine Liste von Funktionsaufrufen pro Modellantwort](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/FunctionInvokingChatClient.cs#L1162-L1192); `AllowConcurrentInvocation` beeinflusst deren Parallelität, nicht die Gesamtzahl. Außerdem zeigt [der nicht streamende Ablauf](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/FunctionInvokingChatClient.cs#L329-L371), dass nach Erreichen des Limits ein letzter Modellaufruf stattfinden kann. Für diesen werden Funktionsdeklarationen aus den Optionen entfernt, aber [andere Tool-Typen bleiben erhalten](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/FunctionInvokingChatClient.cs#L1055-L1082).

**Prüfidee, nicht ausgeführt:** Bei Limit 1 liefert ein Fake-Provider im ersten Turn zwei harmlose Funktionsaufrufe. Beide können ohne separates Host-Limit ausgeführt werden, bevor der Wrapper einen abschließenden Modellturn startet. Modellaufrufe, tatsächlich gestartete Funktionen und externe Seiteneffekte getrennt zählen. Das Testorakel für C# und Python ist unabhängig von der Bibliothek: Das Budget muss die tatsächliche Weitergabe an Provider oder Werkzeug verhindern, nicht nur den Chattext ändern. Kein Lauf mit einem echten Modell.

**Parallelität innerhalb und zwischen Anfragen.** `AllowConcurrentInvocation = false` ordnet Funktionsaufrufe innerhalb einer Anfrage nacheinander an. Zwei gleichzeitige Anfragen an dieselbe Wrapperinstanz können dasselbe Werkzeug trotzdem parallel verwenden. Braucht ein gemeinsam genutztes Werkzeug exklusiven Zugriff, etwa auf eine nicht threadsichere Ressource, muss der Host oder der Werkzeugadapter das separat sicherstellen. [Versionsquelle v11.0.1](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/FunctionInvokingChatClient.cs#L56-L64). Eine Gegenprobe mit zwei gleichzeitigen Anfragen und einem gemeinsamen Fake-Tool wäre ein separater Laufzeittest; hier wurde der Quelltext geprüft.

### Microsoft Agent Framework: Ein Loop-Budget begrenzt nur den gemessenen Agenten

Im [Python-Release 1.29.0](https://github.com/microsoft/agent-framework/releases/tag/python-1.29.0) kann `AgentLoopMiddleware` pro Aufruf ein `AgentBudget` erhalten. Die Bibliothek kennzeichnet diese API als experimentell. Token- und Kostengrenzen werden anhand der gemeldeten Nutzung geprüft, nicht anhand einer Prognose vor dem nächsten Modellaufruf. Ein bereits verbrauchtes Kontingent lässt sich über `current_tokens` oder `current_cost` mitgeben. Ist die Grenze damit schon erreicht, startet die Middleware den Agenten nicht. Wird sie erst während eines Durchlaufs erreicht, kann der gemessene Verbrauch darüber liegen. `run_cost` ist eine Schätzung nach den konfigurierten Preisen, keine Anbieterabrechnung. Eine fehlende vollständige Summe kann als `None` erscheinen; ein bekannter Teilbetrag ist nicht die Gesamtsumme. [Budget-Implementierung](https://github.com/microsoft/agent-framework/blob/cfb601ed0db8b41c6834a85b1d7062af8f28d528/python/packages/core/agent_framework/_harness/_loop_budget.py#L45-L73).

**Zeitgrenze ist nicht gleich Abbruch.** Ohne Streaming kann eine bereits gestartete Iteration zu Ende laufen. Mit Streaming kann die Deadline die laufende Arbeit unterbrechen; die Middleware meldet dann `AgentLoopBudgetTimeoutError` statt einer regulär abgeschlossenen Antwort. Der Zeitwächter unterbricht insbesondere nicht die Judge-, Feedback- und Next-Message-Callbacks zwischen Iterationen. Der Token- und Kostenzähler des Elternagenten enthält weder den Verbrauch eines separaten Judge-Agenten noch den eines von einem Tool aufgerufenen Kindagenten. [Loop-Vertrag](https://github.com/microsoft/agent-framework/blob/cfb601ed0db8b41c6834a85b1d7062af8f28d528/python/packages/core/agent_framework/_harness/_loop.py#L272-L280) · [Grenzen der Deadline](https://github.com/microsoft/agent-framework/blob/cfb601ed0db8b41c6834a85b1d7062af8f28d528/python/packages/core/agent_framework/_harness/_loop.py#L391-L393).

**Praxischeck (20.12.2026):** Unter Linux bestanden mit `agent-framework-core==1.29.0` und simulierten Clients 16 Fälle aus fünf Upstream-Testgruppen: verbrauchtes Startbudget, kumulierter Verbrauch, separater Kindverbrauch sowie Zeitablauf je mit und ohne Streaming. Aus dem Kindagenten-Test: Der Elternagent meldet 10 Tokens und stoppt, obwohl sein Kind zusätzlich 900 Tokens verbraucht hat. Im Nicht-Streaming-Test beendet der bereits gestartete Aufruf seine Arbeit und meldet 50 Tokens trotz gesetzter Grenze von einem Token. Das sind vorgegebene Prüfdaten, keine Messung eines Modells. [Gepinnte Testdatei](https://github.com/microsoft/agent-framework/blob/cfb601ed0db8b41c6834a85b1d7062af8f28d528/python/packages/core/tests/core/test_harness_loop.py#L1546). Keine Aussage zur Abrechnung eines echten Anbieters, zum Abbruch auf dem Modellserver oder zu einer gleichwertigen .NET-API.

**Für einen eigenen Host, in Python wie C#:** Budgets gemeinsam pro Auftrag verwalten. Vor dem Start Budgetanteile für Elternagenten, Judge und Kindaufträge reservieren; nach dem Lauf Verbrauch und unbekannte Werte getrennt verbuchen. Für blockierende Einzelaufrufe eigene Fristen setzen und separat prüfen, ob der Anbieter einen Abbruch bestätigt. Ein Middleware-Stopp allein beweist weder, dass der Server aufgehört hat, noch dass kein externer Effekt eingetreten ist.

### OpenCode: Begrenzte Werkzeugausgabe ist kein begrenzter Lauf

Die [OpenCode-Konfigurationsreferenz](https://opencode.ai/docs/config/#output) dokumentiert unter `tool_output` sichtbare Obergrenzen in Zeilen und Bytes für die aus **einem** Werkzeugergebnis behaltene Ausgabe (`max_lines`, `max_bytes`). Die [Compaction-Einstellungen](https://opencode.ai/docs/config/#compaction) steuern dagegen, wann OpenCode Kontext verdichtet und wie viel jüngerer Kontext erhalten bleiben soll. Aus einer Zeilen- oder Byte-Grenze folgt weder eine feste Zahl von Modell-Tokens noch eine Obergrenze für die Summe vieler Aufrufe.

**MCP-Timeouts sind kein Auftragsbudget.** Die [OpenCode-Dokumentation zu MCP-Timeouts](https://opencode.ai/docs/mcp-servers/#timeouts) nennt beim Abruf am 14.12.2026 drei getrennte Zeiten: `startup` für Verbindung und Initialisierung und `catalog` für das Auflisten jeweils 30 Sekunden, `execution` für Tool-Aufrufe und Abrufe zwölf Stunden. Ein Server-Eintrag überschreibt nur die Schlüssel, die er setzt. Ein niedrigeres `catalog`-Limit macht daher keinen Tool-Aufruf kürzer. Das sind dokumentierte Standardwerte, keine Messung der eigenen Installation und kein Nachweis, dass eine externe Aktion nach Timeout beendet ist. Für einen eigenen Host zusätzlich Gesamtbudget, Wartelimit und den tatsächlichen Abschluss einer relevanten Aktion getrennt prüfen.

**Praxis:** Wenn ein langer Build scheitert, zuerst einen kurzen Fehlerauszug mit relevanter Datei und Zeile an den Agenten geben; das vollständige Protokoll separat als geprüften Nachweis behalten. Nicht „keine Fehler“ melden, wenn nur ein gekürzter Ausschnitt geprüft wurde. Pro Auftrag zusätzlich Aufrufzahl und Modellverbrauch mitführen. Quellenprüfung 13.12.2026; keine Aussage über konkrete Defaults oder die Wirkung auf einen bestimmten installierten Stand, kein Laufzeittest.

### OpenCode: Bei nativer Compaction auch den Datenweg prüfen

Die [OpenCode-Dokumentation](https://opencode.ai/docs/compaction) unterscheidet die Zusammenfassung durch OpenCode (`summary`) von der Kompaktierung durch den Anbieter (`native`). Beim zweiten Weg geht der Gesprächskontext an den Compaction-Endpunkt des Providers. Das zurückgegebene, für den Client nicht lesbare Ergebnis steht zusammen mit jüngeren Nachrichten und Anhängen im weiteren Kontext. Eine Einstellung am Modell kann die Einstellung am Provider überschreiben. Eine lokal gestartete OpenCode-Oberfläche belegt deshalb nicht, dass die Daten auch bei der Kompaktierung lokal bleiben.

Für eine rein lokale Vorgabe den tatsächlich verwendeten Anbieter und den Datenweg der Zusammenfassung sowie bei modellbezogenen Überschreibungen getrennt prüfen. Ein kompakter Kontext ist keine dauerhafte Projektakte: Verbindliche Entscheidungen und nächste Schritte weiterhin in der dafür vorgesehenen Aufgabenquelle ablegen. Quellenprüfung 13.12.2026; Unterstützung für Ollama oder andere lokale Endpunkte wurde hier nicht nachgewiesen, kein Laufzeittest.

## Ollama: Usage im letzten Stream-Chunk erfassen

Für einen wiederholbaren 32K-/64K-Vergleich liefert die [native Chat-API](https://docs.ollama.com/api/chat) serverseitige Messwerte: `prompt_eval_count` für Eingabetokens, `prompt_eval_cached_count` für aus dem Cache gelesene Eingabetokens und `eval_count` für erzeugte Tokens. Die zugehörigen Zeiten sind laut [Usage-Referenz](https://docs.ollama.com/api/usage) in Nanosekunden; `prompt_eval_duration` bezieht sich auf nicht aus dem Cache gelesene Eingabetokens. Cache-Tokens sind eine Teilmenge, keine zusätzliche Eingabe. Bei Streaming stehen die Usage-Felder laut Doku im letzten Chunk mit `done: true`. Fehlt er nach einem Abbruch oder fehlt ein Feld in der verwendeten Version, die Messung dafür als unbekannt behandeln, nicht als Null.

**Prüfidee für Python und C#:** Beide Adapter mit demselben künstlichen Stream prüfen: ein Nutztext-Chunk und ein Abschluss-Chunk mit 11 Eingabetokens, davon 8 aus dem Cache. Erwartung: 11 Eingabetokens und 8 Cache-Treffer, nicht 19 Eingabetokens. Fehlt der Abschluss-Chunk, sind diese Zähler unbekannt, auch wenn bereits Text sichtbar ist. Zusätzlich am Client die Zeit zwischen dem Absenden des zweiten Chats und dessen erstem sichtbaren Text messen. Die Server-Zähler ersetzen weder diese Messung noch eine isolierte Messung der Queue-Zeit. Das Beispiel prüft den Datenvertrag, nicht Modellgeschwindigkeit oder RAM. Quellen geprüft am 13.12.2026; kein Ollama- oder OpenCode-Lauf und kein Nachweis zur Ausgabe derselben Felder über eine OpenAI-kompatible Schnittstelle.

### Ollama v0.40.22: Cache-Tokens über die OpenAI-kompatible Chat-Route

Beim gepinnten [Ollama-Tag v0.40.22](https://github.com/ollama/ollama/releases/tag/v0.40.22) bildet der [Chat-Adapter](https://github.com/ollama/ollama/blob/v0.40.22/openai/openai.go#L272-L283) den nativen Gesamtwert auf `usage.prompt_tokens` ab. Der Cache-Anteil wird getrennt als `usage.prompt_tokens_details.cached_tokens` übertragen, **wenn** der native Wert vorhanden ist; er wird nicht zu den Eingabetokens addiert. Null Cache-Treffer und ein fehlendes Feld sind unterscheidbar. Für Streaming schreibt der [SSE-Writer](https://github.com/ollama/ollama/blob/v0.40.22/middleware/openai.go#L159-L179) bei `stream_options.include_usage: true` den separaten Usage-Chunk vor `[DONE]`. Ein Client darf diesen Chunk nicht verwerfen, weil er keine Antwortauswahl enthält. Ohne Usage-Chunk oder ohne Cache-Teilwert die jeweilige Messung als unbekannt behandeln. Das ist am Quellcode dieser Version belegt, nicht an einem laufenden Server geprüft (14.12.2026).

**Beim Import aus OpenCode getrennt zählen:** Im [Quellstand 6f05140](https://github.com/anomalyco/opencode/blob/6f0514052a3c859894ad01bb14cc14dda1e44b96/packages/core/src/session/usage.ts#L8-L19) übernimmt der Sitzungszähler als `input` nur die nicht gecachten Eingabetokens. Cache-Lese- und -Schreibwerte stehen daneben; fehlende Werte werden auf null normalisiert. Eine Sitzungsanzeige von null unterscheidet damit nicht zwischen „Provider meldete null Treffer“ und „Provider meldete nichts“. Für die Auswertung einer kompatiblen Ollama-Verbindung daher den Rohzähler samt Feldpräsenz pro Anfrage getrennt vom OpenCode-Zähler festhalten. Vergleichsfälle: Rohwert fehlt, Rohwert ist null, Rohwert ist positiv. Nur Quellprüfung, kein Laufzeitvergleich (14.12.2026).

## Ein Queue-Limit begrenzt keine wartenden Producer

Eine Warteschlange mit Kapazität eins enthält höchstens einen gepufferten Auftrag. Startest du für jede Anfrage trotzdem sofort einen neuen Task, der asynchron auf einen Platz wartet, können sich vor dem Puffer viele weitere offene Schreibvorgänge sammeln. `qsize()` bzw. `Reader.Count` zählen gepufferte Elemente, nicht wartende Producer oder bereits von einem Worker entnommene Aufträge. Ein kleiner Puffer ist deshalb kein Nachweis für begrenzten Arbeitsspeicher, wenige offene HTTP-Anfragen oder freie Modellslots.

**Synthetische Prüfung, 21.12.2026:** Auf Linux lief derselbe Versuch je dreimal mit Python 3.12.16 und .NET 10 (SDK 10.0.405). Ohne Consumer blieb genau ein Element gepuffert, während 24 Schreibvorgänge auf Platz warteten. Die sofortige Aufnahme des 25. Schreibvorgangs scheiterte bei vollem Puffer; der Abbruch der 24 wartenden Vorgänge hinterließ nur das zuvor aufgenommene Element. Die Werte sind keine Kapazitäts- oder RAM-Messung am Modellserver.

Quellen: [Python 3.12: `asyncio.Queue`](https://docs.python.org/3.12/library/asyncio-queue.html#queue) und [Microsoft: `System.Threading.Channels` im Modus `Wait`](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels#full-mode-behavior). Andere .NET-Vollmodus-Varianten verwerfen Elemente; deren Bestätigung nicht wie die des Modus `Wait` auswerten.

**Für einen Agent-Host:** Zulassung vor dem Start zusätzlicher Arbeit begrenzen. Wenn Warten erlaubt ist, nur mit einer separat begrenzten Zahl wartender Anfragen und einer Frist. Bei vollem Hintergrundpuffer kann `put_nowait` mit `QueueFull` bzw. `TryWrite` bei `FullMode.Wait` eine sofortige, explizite Rückmeldung ermöglichen. Nicht einfach unbegrenzt viele Tasks hinter ein Semaphor stellen. Erfasse getrennt: wartende Producer, Füllstand, aktive Worker, Aufnahme/Ablehnung und Zeit bis zur tatsächlichen Verarbeitung. Ein laufender Auftrag wird durch die Freigabe eines Pufferplatzes nicht beendet.

### Gegenprobe in Python und C#

```python
import asyncio

async def main():
    q = asyncio.Queue(maxsize=1)
    q.put_nowait(0)
    puts = [asyncio.create_task(q.put(i)) for i in range(1, 25)]
    await asyncio.sleep(0)
    assert q.qsize() == 1
    assert sum(not p.done() for p in puts) == 24
    try:
        q.put_nowait(25)
    except asyncio.QueueFull:
        pass
    else:
        raise AssertionError("full queue allowed another item")
    for p in puts:
        p.cancel()
    results = await asyncio.gather(*puts, return_exceptions=True)
    assert all(isinstance(r, asyncio.CancelledError) for r in results)
    assert q.get_nowait() == 0 and q.empty()
    q.task_done()
    await q.join()
    print("capacity=1 waiting=24 canceled=24")

asyncio.run(main())
```

```csharp
using System.Threading.Channels;

var channel = Channel.CreateBounded<int>(new BoundedChannelOptions(1)
{
    FullMode = BoundedChannelFullMode.Wait
});
if (!channel.Writer.TryWrite(0)) throw new Exception("initial write");
using var cancel = new CancellationTokenSource();
var writes = Enumerable.Range(1, 24)
    .Select(i => channel.Writer.WriteAsync(i, cancel.Token).AsTask()).ToArray();
if (channel.Reader.Count != 1 || writes.Count(t => !t.IsCompleted) != 24 ||
    channel.Writer.TryWrite(25))
    throw new Exception("capacity or wait count");
cancel.Cancel();
try
{
    await Task.WhenAll(writes);
    throw new Exception("cancellation did not propagate");
}
catch (OperationCanceledException) when (writes.All(t => t.IsCanceled)) { }
if (!channel.Reader.TryRead(out int value) || value != 0 || channel.Reader.TryRead(out _))
    throw new Exception("canceled write reached the buffer");
Console.WriteLine("capacity=1 waiting=24 canceled=24");
```

### Erfolgreiches Schreiben ist nicht immer eine Aufnahmebestätigung

**Quellenprüfung 23.12.2026 (.NET 10.0.0):** Bei einem vollen `Channel<T>` mit Kapazität eins enthält der Puffer bereits Auftrag A. Ein anschließendes `TryWrite(B)` kann je nach `FullMode` unterschiedliche Folgen haben:

| FullMode | Rückgabe | Im Puffer | Verworfen |
| --- | --- | --- | --- |
| Wait | false | A | keiner; B nicht aufgenommen |
| DropWrite | true | A | B |
| DropOldest | true | B | A |
| DropNewest | true | B | A |

Bei mehr als einem gepufferten Element unterscheiden sich die beiden letzten Modi: `DropOldest` entfernt das älteste, `DropNewest` das zuletzt gepufferte Element. Der [Implementierungspfad von TryWrite](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L412-L441) zeigt auch, dass der optionale `itemDropped`-Callback nach Freigabe der internen Sperre aufgerufen wird. Die [Originaltests](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.Channels/tests/BoundedChannelTests.cs#L329-L399) prüfen erfolgreiche Schreibrückgaben trotz Verlusten und den Callback außerhalb der Sperre.

Eine weitere wichtige Grenze ergibt sich daraus: Wirft der Callback beim Ersetzen eines Elements eine Ausnahme, wurde das neue Element bereits eingereiht. Ein blindes Retry aufgrund dieser Ausnahme wäre also keine sichere Rückabwicklung. Der Callback ist auch keine dauerhafte Bestätigung für den gesamten Auftrag oder eine atomare Transaktion mit einem externen Task Store. Er sollte kurz sein, keine ungeplanten Ausnahmen nach außen geben und die Identität verworfener Arbeit eindeutig erfassen. Für verbindliche Arbeitsaufträge bietet sich der Modus `Wait` mit begrenzten wartenden Producern oder eine explizite Ablehnung an; absichtliches Verwerfen eignet sich eher für ersetzbare Status- oder Fortschrittsmeldungen.

**Kleine C#-Gegenprobe (aus dem Quellcode abgeleitete Erwartung, nicht ausgeführt):**

```csharp
using System.Threading.Channels;

var dropped = new List<string>();
var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(1)
{
    FullMode = BoundedChannelFullMode.DropWrite
}, dropped.Add);

if (!channel.Writer.TryWrite("A") || !channel.Writer.TryWrite("B"))
    throw new Exception("unexpected write result");

if (!channel.Reader.TryRead(out string? kept) || kept != "A" ||
    dropped.Count != 1 || dropped[0] != "B")
    throw new Exception("unexpected drop behavior");
```

Der vorangehende Python-Versuch mit `asyncio.Queue.put_nowait` zeigt dagegen explizite Ablehnung über `QueueFull` bei voller Queue; ein selbst implementierter Drop-Adapter müsste eigene Regeln für verworfene Aufträge definieren. Für den Leistungsvergleich zählen abgelehnte und verworfene Aufträge getrennt von aufgenommenen, abgeschlossenen und fachlich abgenommenen Aufträgen. Die ursprüngliche Quellprüfung wurde am 24.12.2026 durch den [ausgeführten Channel-Praxisnachweis](channel-trywrite-auftragsannahme.md#praxisnachweis-exception-und-bereitschaft-am-echten-channel) ergänzt: 16/16 Sollfälle zweimal, darunter Callback-Exceptions in drei Modi sowie zwei Producer mit positivem Bereitschaftssignal und nur einer erfolgreichen Aufnahme. Keine Modellserver-Messung.

