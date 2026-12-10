---
title: "Context Engineering: Kontext und Ressourcenverbrauch pro Agentenauftrag begrenzen"
kind: guide
updated: 2026-12-09
tags: [context-engineering, budgets, opencode, local-inference, tools]
description: "Warum ein Tokenlimit pro Request nicht genügt und wie ein Host Modell-, Werkzeug- und Auftragsbudgets getrennt durchsetzt."
---

# Context Engineering: Kontext und Ressourcenverbrauch pro Agentenauftrag begrenzen

Ein Modell mit großem Fenster kann trotzdem unverhältnismäßig teuer werden: Der Agent überträgt womöglich denselben Werkzeugkatalog und dieselben Suchergebnisse bei mehreren Modellaufrufen. Umgekehrt spart ein kleinerer Prompt wenig, wenn der Agent wegen fehlender Belege mehrfach nachladen oder neu ansetzen muss. Das Ziel ist **Ressourcenverbrauch je brauchbarem Ergebnis**, nicht die kleinste Promptzahl.

Run-Budgets begrenzen Verbrauch, nicht den Zugriff auf Dateien oder Dienste. Wie sich diese zweite Grenze pro Werkzeug prüfen lässt, zeigt die Vertiefung zu [externen Sandboxes für Coding-Agenten](externe-sandboxes-coding-agenten.md).

## Drei getrennte Stellschrauben

| Grenze | Was der Host durchsetzt | Was bei Erreichen passiert |
| --- | --- | --- |
| **Pro Request** | Systemregeln, Auftrag, geprüfter Projekt-/Aufgabenstand und Ausgabereserve zuerst; danach kurze Belege, relevanter Verlauf und nur die zur Phase passenden Toolschemas. Sichtbarer Text und ggf. Thinking teilen sich das tatsächlich bereitgestellte Ausgabeprofil. | Große Tool-Ergebnisse kürzen oder als zugriffsgeschützte Referenz ausgeben. Wenn Pflichtkontext nicht passt, Aufgabe teilen oder begründet anhalten, nie Schutzregeln entfernen. |
| **Pro Run** | Kumulierte Input-/Output-Tokens, Modellturns, Tool-Calls, Retries, Laufzeit und Tool-Zeit/Bytes. Ein Retry verbraucht Budget; ein Tool-Time-out ist kein Beweis, dass eine externe Aktion keine Wirkung hatte. Bei fehlender Anbieter-Usage konservativ reservieren statt null zu verbuchen. | Geprüften Zustand, Belege und nächste Aktion speichern. Als unvollständig, wartend oder gestoppt kennzeichnen; für eine bereits angestoßene Wirkung zuerst Quittung/Status abgleichen. |
| **Pro Maschine** | Interaktive und Hintergrundarbeit separat zulassen. Modellslots/VRAM, CPU-Worker, Storage und Queue-Alter unabhängig begrenzen. Nicht davon ausgehen, dass ein kurzer Chat einen bereits laufenden Modellturn verdrängen kann. | Hintergrund aufschieben, volle Queue sichtbar ablehnen oder in Ruhefenstern verarbeiten; kein stiller Providerwechsel. |

Beispiel für einen eng geschnittenen **Recherche-Run**, keine Universalvorgabe: pro Request maximal 8.192 Input-Tokens plus 1.024 Outputreserve, über den Run maximal 24.000 Input-/3.072 Output-Tokens und vier Modellturns, dazu bis zu drei gezielte Tool-Aufrufe, höchstens ein korrigierender Retry und 90 Sekunden aktive Laufzeit. Vor jedem Dispatch den Rest neu prüfen. Waiting for Approval belegt keinen Rechenslot; Wiederaufnahme benötigt bestätigten Zustand aus Issue, Projektakte oder Task-Store, nicht einen beliebig langen Chat. [Kapitel Kontextverwaltung](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/03_Kontextverwaltung.md), [Function Calling und getrennte Autorisierung](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/01_Function_Calling.md).

## Praxisbeispiel: Der nächste Request passt, der Auftrag hat aber sein Budget fast verbraucht

**Rechenbeispiel, keine Messung:** Ein Rechercheauftrag darf pro Modellaufruf höchstens **8.192 Input-Tokens** senden, insgesamt höchstens **24.000**. Die bisherigen Aufrufe haben 18.000 verbraucht. Der nächste Entwurf umfasst 7.900. Er passt für sich genommen, würde den Auftrag aber um 1.900 Tokens überziehen.

| Lage | Was die Anwendung tut | Was der Benutzer sieht |
| --- | --- | --- |
| Pflichtkontext passt nach dem Kürzen in die verbleibenden 6.000 Tokens; auch Ausgabereserve, Zeit und Aufrufzahl reichen. | Einen kurzen Ausschnitt und einen Verweis auf den vollständigen Beleg einsetzen. Zugriffsprüfung, Aufgabenstand und nötige Vorgaben behalten. Verbrauch bzw. konservative Schätzung vor dem Aufruf gegen **beide** Grenzen prüfen. | Der Auftrag läuft weiter. Beleg und Quelle bleiben im Ergebnis überprüfbar. |
| Pflichtkontext passt nicht, oder eine andere Grenze ist erreicht. | Keinen zusätzlichen Modellaufruf starten. Geprüfte Teilbefunde, fehlende Nachweise und nächsten Schritt speichern. Eine Fortsetzung bekommt ein neues begrenztes Budget, keine automatisch erweiterten Rechte. | „Zwei Quellen geprüft. Der Abgleich mit der dritten steht aus.“ Nicht „Recherche abgeschlossen“. |
| Ein schreibendes Tool war bereits gestartet, seine Antwort fehlt. | Den Versuch als **Wirkung unklar** speichern. Nach Möglichkeit erst den Zielzustand lesend prüfen. Keinen Schreibaufruf allein wegen des Timeouts wiederholen. Einen noch laufenden Worker erst bei bestätigtem Ende aus der Belegung herausnehmen. | „Die Änderung wurde angefragt, ist aber noch nicht bestätigt.“ |

**So lässt sich die Regel abnehmen:** Stelle denselben Modellaufruf einmal mit 18.000 und einmal mit 16.000 bereits verbrauchten Input-Tokens bereit. Bei sonst gleichen, ausreichenden Budgets muss der Host 7.900 Tokens im ersten Fall ablehnen und im zweiten zulassen. Prüfe dabei die Zahl der **tatsächlichen** Modellaufrufe und den gespeicherten Arbeitsstand. Die Meldung im Chat allein sagt nicht, ob der Host den Aufruf unterbunden hat. Das [ausführbare Timeout-Labor in Python und C#](../dotnet/timeout-ist-kein-worker-stopp.md) prüft separat das Worker-Ende, nicht diese Budgetrechnung.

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

**Abnahmevorschlag:** Ein Fake-Client liefert vor und nach einem harmlosen Werkzeugaufruf etwa 300 und 450 Input-Tokens. Erwarte außen 750 für die ganze Operation, innen 300 und 450 über zwei Aufrufe. Bei beiden Messpunkten Namen oder Scope trennen; ihre Werte nicht zu 1.500 addieren. Die größte Eingabe im Beispiel ist 450 und nicht 750. Die Abgrenzung zum [Kompaktieren im Handbuch](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/04_Context_Compaction.md) bleibt bestehen: Mehrere gemessene Aufrufe sagen für sich nichts darüber, ob ein Kontext verdichtet wurde.
