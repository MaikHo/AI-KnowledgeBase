---
title: "Tool Calling mit kleinen lokalen Modellen: Werkzeugverträge und Fehlergrenzen"
kind: guide
updated: 2026-12-29
tags: [agentic-ai, orchestration, tool-calling, json-schema, local-llm, ollama]
---

# Tool Calling mit kleinen lokalen Modellen: Werkzeugverträge und Fehlergrenzen

**Kurzurteil:** Ein Tool Call ist erst erfolgreich, wenn der gewünschte Zustand nachweisbar erreicht wurde. Ein flaches Schema für eine einzelne Operation half in diesem Versuch. Die strikte Validierung, der Vergleich mit der erwarteten Revision und die menschliche Freigabe blieben dabei bestehen. Die Folgeversuche zeigen, warum zusätzlich der Auftrag begrenzen muss, welche Operationen überhaupt angeboten werden.

## Fakten: Versuchsaufbau

Untersucht wurde ein lokaler Aufgaben-Store. Das Modell sollte Aufgaben anlegen, den nächsten ausführbaren Task lesen und nach separater menschlicher Prüffreigabe einen Statuswechsel beantragen. Der Store lag in SQLite, unabhängig vom Chatverlauf. Verwendet wurden ausschließlich synthetische Aufgaben und temporäre Arbeitskopien. Die Freigabe im Test wurde über einen getrennten Eingang der Fixture gesetzt, nie vom Modell.

- **Stack:** OpenCode 2.4.4, Ollama 0.40.21 unter Linux auf CPU, `qwen3:1.7b` Q4_K_M, effektives Laufzeit-Kontextfenster 8192. Ergänzende Läufe mit `qwen3:4b` Q4_K_M dienten als Probe, nicht als fairer Größenvergleich.
- **Transport:** OpenAI-kompatibler HTTP-Endpoint auf Loopback. Der Relay erfasste angebotenes Werkzeug, strukturierte `tool_calls` im SSE-Strom, Argumentlängen und danach zurückgesendete Tool-Ergebnisse, keine Chat- oder Tool-Inhalte. SQLite war der unabhängige Zustandsnachweis.
- **Vergleich:** Verschachtelter Einzelvertrag gegen flachen Einzelvertrag. Für den direkten Vergleich: dieselben Aufträge, leere Akte je Variante, gleiches Prüfskript, Temperatur 0, `reasoning_effort=none`, 90-s-Budget je Phase. Die Varianten delegierten an dieselbe interne Mutation. Das ältere explorative Prompt-Suffix `/no_think` ist nicht mit der HTTP-Einstellung gleichzusetzen. Der gesetzte Parameter ist in [Ollamas versionierter Implementierung](https://github.com/ollama/ollama/blob/v0.40.21/openai/openai.go#L595-L606) nachvollziehbar.
- **Fixture vs. echtes Modell:** 26 native OpenCode-Fälle mit deterministischem Modellanbieter sowie zehn CLI-/SQLite-Fälle bestanden auf dem flachen Stand. Unter anderem wurden fehlende oder alte Revisionen und das alte verschachtelte Format abgewiesen, ohne den Store zu verändern. Diese Prüfungen belegen die Durchsetzung des Vertrags, nicht die Modellfähigkeit.

## Fakten: Ergebnisse

| Fall | Beobachtung | Persistentes Ergebnis |
|---|---|---|
| Explorative Sammelaufnahme mit 1.7B, freier Prompt bzw. Kurzprompt | Zwei getrennte Läufe, 110,0 s bzw. 50,2 s. Rückmeldung oder sichtbarer Werkzeugname reichten nicht als Nachweis. | Erwartete zwei Aufgaben nicht nachgewiesen. |
| Isolierter Lesezugriff mit 1.7B | 23,7 s; strukturierter Tool Call und Ergebnis im Folge-Request. | Der nächste Task wurde aus der vorbefüllten Akte gelesen. Kein Schreibvorgang. |
| Isolierte Einzelaufnahme mit breitem Schema | 10,4 s; Provider beendete mit `stop`, ohne strukturierten Aufruf oder Argumente. | Kein neuer Task: Die Anfrage erreichte die Mutation nicht. |
| Engeres Diagnoseschema, danach natives Einzelwerkzeug | Diagnostisches Einzelschema: Aufnahme nach 19,0 s. Natives Einzelwerkzeug bei unverändertem Tool-Angebot: nach 22,1 s mit strukturiertem Aufruf. | Neuer geplanter Task; Revision genau einmal erhöht. Bestehende Aufgabe blieb unverändert. |
| Direkter Vergleich, verschachteltes Einzelwerkzeug | Modell nutzte die falsche Ebene und ließ die Revision weg. Erste Aufnahme scheiterte am 90-s-Budget. | Keine erfolgreiche Aufnahme. |
| Direkter Vergleich, flaches Einzelwerkzeug | Zwei Aufnahmen in 44,7 s und 57,3 s. In einer frischen Session nach Prozessneustart richtiger nächster Task in 36,5 s. | Revision 2: T-001 (Priorität 80) und T-002 (60, abhängig von T-001). Beide geplant. Wiederaufnahme ohne Mutation. |
| Statuswechsel danach, verallgemeinertes Werkzeug | 65,3 s, fünf abgewiesene Aufrufe; unter anderem nur `op` und `revision` statt der aktionsspezifischen Pflichtfelder. | Kein Statuswechsel. Revision 3 entsprach ausschließlich der vorherigen Prüffreigabe. Modellseitiger Prüfnachweis und Archivierung nicht erreicht. |
| Weitere explorative Läufe mit 4B | Zweieraufnahme nach 120 s nicht abgeschlossen; isolierte Lese- und Schreibprobe überschritten ein Budget von je 100 s ohne strukturierten Aufruf. | Kein Nachweis aus diesen Läufen; kein Urteil „größer ist schlechter“. |

**Grenzen:** Kleine Fallzahl, kein allgemeiner Modellbenchmark. Die Prompt-/Transportvarianten der explorativen Serie sind keine kontrollierte Kausalanalyse. Die A/B-Probe ändert den sichtbaren Einzelvertrag; sie belegt den konkreten Fall, nicht die Überlegenheit flacher Schemata für alle Modelle. Aufgaben, Zielprioritäten und Abhängigkeit waren vorgegeben. Geprüft wurde ihre korrekte Verarbeitung, nicht die automatische Ableitung aus unklaren Anforderungen. Die Übergabe an eine produktive Umsetzung, der ganze Modell-Lebenszyklus und LM Studio wurden damit nicht abgenommen.

## Einordnung: Architekturprinzipien für eigene Agenten

1. **Die einfachste Modell-Schnittstelle darf eine reichere Domänenschicht haben.** Exponiere bei wiederkehrenden Fehlern lieber eine fachlich benannte Operation mit wenigen, klaren Feldern als ein Mehrzweck-Tool mit `op` und vielen nur bedingt benötigten Feldern. Ein Adapter kann flache Argumente in interne Domänenobjekte übersetzen. Nicht jedes interne Feld muss das Modell kennen; sicherheitsrelevante Vorbedingungen bleiben jedoch verbindlich. Mehr Werkzeuge sind ebenfalls ein Trade-off: Auswahl und Kontextkosten messen.
2. **Schema, Domäne und Berechtigung bleiben getrennte Prüfungen.** [JSON Schema](https://json-schema.org/draft/2020-12/json-schema-validation) beschreibt etwa Typen und Pflichtfelder. Weder ein syntaktisch valider Aufruf noch eine strukturierte Antwort beweist, dass der Statuswechsel fachlich zulässig oder die Aktion genehmigt ist. Den tatsächlich empfangenen Aufruf serverseitig parsen und validieren; dann Rolle, Scope, erwartete Revision und erlaubten Zustandsübergang prüfen. Fehlende Revision niemals still durch den aktuellen Wert ersetzen. Freigabe und Ausführung nicht vom selben Modellbehauptungspfad abhängig machen.
3. **Zustand und Bestätigung getrennt messen.** Werkzeug angeboten, strukturiert gewählt, geparst, validiert, ausgeführt, persistiert, vom Modell bestätigt: getrennte Ereignisse. Eine fertige Chatantwort kann trotz fehlender Mutation erscheinen; umgekehrt kann der Commit erfolgt sein, obwohl Antwort oder Verbindung fehlen. Der Orchestrator sollte die autoritative Akte anhand einer Operations-ID prüfen können. Die Revision schützt gegen Änderungen auf veraltetem Stand; sie ist kein Ersatz für Idempotenz oder Abgleich nach einem unklaren Commit.
4. **Fehler mit einem klaren nächsten Schritt beantworten.** Bei Schemafehlern fehlende Felder maschinenlesbar zurückgeben; bei Revisionskonflikt erst neu lesen und den Auftrag abgleichen; ohne Freigabe nicht erneut versuchen. Nach Timeout Zustand prüfen, bevor eine Schreibaktion wiederholt wird. Eine kleine Fehlerklasse plus stabile Kennung hilft mehr als „try again“. Die konkrete Runtime setzte eine Schrittgrenze von sechs und die Fixture beobachtete die terminale Anfrage mit `tool_choice: none`. Für eigene Orchestratoren zusätzlich Zeit- und Wiederholungsbudget pro Aktion definieren; ein Laufzeitlimit ist keine Autorisierungsregel.
5. **Seiteneffekt und Auditspur gemeinsam denken.** Lokal Änderungen, neue Revision und Operationsnachweis dort transaktional sichern, wo sie zusammengehören. Bei externen Systemen gilt diese Atomarität nicht automatisch. Bei unbekanntem Ergebnis mit dem Zielsystem abgleichen oder einen dafür nachgewiesenen Idempotenzmechanismus verwenden; keinen zweiten Aufruf aufgrund eines fehlenden Chatverlaufs auslösen.

### Kleines Fehlerformat als Entwurf, nicht als gemessene Implementierung

```json
{
  "code": "schema_error",
  "missing": ["taskId", "newStatus"],
  "retryable": true,
  "next": "correct_arguments_once"
}
```

Der Controller deckelt auch bei `retryable: true` die Wiederholungen und zählt identische Fehler. Für `revision_conflict` ist der nächste Schritt `read_and_reconcile`, für `approval_required` `wait_for_human`, für `outcome_unknown` `check_operation_status`. Ein Fehlerformat wie dieses hilft bei der Diagnose; seine Wirksamkeit mit dem getesteten Modell ist **noch nicht belegt**.

### Controller-Vertrag: Vorschlag, Entscheidung und Wirkung

| Verantwortung | Autoritative Instanz |
|---|---|
| Fachliche Bedeutung | Das Modell schlägt Ziel, Prüfkriterien und notwendige Abhängigkeiten vor. Bei ausdrücklich offener Fachfrage wählt der Controller einen Klärpfad ohne Schreibwerkzeuge. Fachlich fehlende Abhängigkeiten darf weder das Modell als sicher behaupten noch der Controller erraten. |
| IDs und Auswahl | Der Controller vergibt IDs, übersetzt qualitative Priorität in die interne Skala und ermittelt aus dem gespeicherten Graphen, was ausführbar ist. Eine stabile Sortierregel lässt sich ohne Modell testen. |
| Phase und Lebensdauer | Entwurf und gelesene Revision dürfen sitzungsgebunden und verwerfbar sein. Aufgaben, Prüfnachweise und Freigabezustand bleiben in der führenden Akte. Nach einem Neustart neu lesen. Ein zwischengespeicherter Lesestand ist weder Sperre noch Freigabe. |
| Autorisierung und Wirkung | Fachliche Freigabe und Abnahme kommen aus einem getrennten menschlichen Kanal. Die Anwendung prüft Rolle, Phase, Scope, Revision und erlaubten Übergang vor der Mutation. Nach dem Commit ist eine werkzeuglose Quittung ausreichend; die Nachricht selbst ist nicht der Nachweis. |

**Entscheidende Gegenprobe:** Ein formal valider Statuswechsel kann nach Rollenrecht erlaubt und für den konkreten Auftrag trotzdem falsch sein. Genau das geschah beim Nachweisversuch. Prüfe deshalb gleichzeitig die erwünschte Änderung und die Unverändertheit aller anderen Zustände: etwa Revision genau +1, nur ein neuer Beleg, keine Änderung an Status, anderen Tasks oder Abnahme. Eine eigene Nachweisphase und eine werkzeuglose Quittung machen diese Grenze überprüfbar; ein Prompt-„STOP“ allein nicht. [Belegte Phasentrennung und werkzeugloser Abschluss](https://github.com/MaikHo/OpenCodeBuch/blob/31d13fc0170b21d39ed130043f6cc5055c752082/maintainer/design-15-task-admin.md#abschluss-folgeaufgabe-und-optionaler-arbeitsplan).

**Abgeleitete Ansicht, keine zweite Wahrheit:** Ein lesbarer Arbeitsplan kann Scope und Testbedingung aus der Akte projizieren, ohne sie dort ein zweites Mal zu führen. Die Anwendung muss Fälle mit gültiger Aktenrevision, aber fehlgeschlagener Dateiausgabe explizit behandeln. Database-Commit und Dateiausgabe sind nicht dieselbe Transaktion; ein erfolgreich angezeigter Plan erteilt keine Freigabe. Als zusätzlicher Architekturtest: bereits vorhandene manuelle Arbeitsakte schützen und beim Wiederanlauf den autoritativen Zustand neu prüfen.

### Gegenprobe: Vorschau ist keine Freigabe

In einer [separaten OpenCode-Kernprobe](https://github.com/MaikHo/OpenCodeBuch/issues/12) las Qwen3.5 2B Q8_0 die synthetische Arbeitsakte über das native Werkzeug und gab den Testmarker korrekt wieder, nannte aber die **Akte** statt der darin verzeichneten **Zieldatei** als Änderungsumfang (57,41 s). Nachdem die korrekte Zuordnung als Testeingabe bereitgestellt wurde, behauptete es in der Bestätigung sogar eine bereits erteilte Freigabe; zu diesem Zeitpunkt gab es weder Werkzeugfreigabe noch Dateiänderung. Bedingungen: OpenCode 2.4.4, Ollama 0.40.21, lokaler Linux-CPU-Lauf, 8192 Laufzeitkontext, Temperatur 0, Thinking aus. Der zugehörige Planungsversuch endete nach rund 151 s mit sichtbaren Leseereignissen, aber ohne nutzbaren Plan. Keine Produktänderung und kein allgemeines Modellurteil.

Für einen eigenen Orchestrator bedeutet das: Eine fachliche Vorschau sollte Pfade, Scope und Prüfkriterium aus dem führenden Datensatz **deterministisch** projizieren. Das Modell darf sie erklären, nicht neu bestimmen. Die Anwendung muss auch eine überzeugend formulierte Freigabebehauptung ohne autoritativen Freigabedatensatz ignorieren. Separat messen: Hat das Werkzeug gelesen? Stammt der konkrete Pfad aus dem gelesenen Datensatz? Liegt eine echte Freigabe vor? Was wurde tatsächlich geändert? Für Timeout-Diagnosen zusätzlich Anlauf, Prompt-Verarbeitung, Werkzeugrunden und Endantwort getrennt betrachten; ein Timeout nach mehreren gültigen Aufrufen ist nicht derselbe Fehler wie ein fehlender oder nicht erreichbarer Runner.

Beim isolierten Review desselben Stacks entstand eine ähnliche Trennung zwischen Agenten: Das Review-Kind las einen bereitgestellten Diff und die Datei mit dem fehlenden Testnachweis, lieferte aber vor 210 s keinen auswertbaren Befund an die Hauptsitzung. Für einen Orchestrator sind daher **Artefakt gelesen**, **Befund erzeugt** und **Befund am Auftrag angekommen** eigene Prüfpunkte. Ohne Letzteres darf der Parent nicht „Review abgeschlossen“ melden.

## Praxischeck für einen eigenen Orchestrator

1. **Zuerst deterministisch:** Synthetischen Store und Mock-Provider aufsetzen. Leseaufruf, gültige Mutation, falsches Format, veraltete Revision, fehlende Freigabe und doppelte Operations-ID als getrennte Fälle prüfen. Vorher-/Nachher-Zustand gegen die erwartete Revision und Wirkung abgleichen.
2. **Danach echtes Modell:** Version, Modell-ID/Digest, Quantisierung, Providerprofil, Kontextbudget, Prompt und Zeitlimit pinnen. Für einen A/B-Test nur einen Vertrag ändern und mehrere frische Wiederholungen durchführen. Für jede Phase die Quote `strukturiert / valide / dauerhaft angewendet` ausweisen; Wiederholungen und Timings ergänzen. Ein erfolgreicher Lesetest zählt nicht als Schreibtest.
3. **Dann Wiederanlauf:** Prozess nach Commit und vor der Antwort beenden, frische Sitzung starten, Operations-ID abgleichen. Nachweisen, dass das Modell keine alten Chatdaten braucht und der Worker keinen zweiten Effekt produziert. Einen Test mit menschlicher Freigabe und davon getrennter endgültiger Abnahme hinzufügen.

## Folgeversuche: Phasen, gültige Auswahl und Wiederaufnahme

**Fakten:** Der [spätere Versuchsstand](https://github.com/MaikHo/OpenCodeBuch/blob/31d13fc0170b21d39ed130043f6cc5055c752082/maintainer/design-15-task-admin.md#abnahmenachweis-der-natürlichen-planung) prüfte die offene Statusfrage und zusätzlich einen freien Fachauftrag, diesmal ohne vorgegebene IDs, Revision oder Werkzeugargumente. Der Stack blieb OpenCode 2.4.4 und Ollama 0.40.21 unter Linux/CPU mit 8192 Laufzeitkontext, Temperatur 0 und `reasoning_effort=none`. Qwen3 1,7B lief in Q4_K_M; für die erfolgreiche freie Planung kam Qwen3.5 2B Q8_0 (Ollama-Modell-ID `0689d44085e0`) zum Einsatz.

| Probe | Beobachtung und nachgewiesene Wirkung |
|---|---|
| Breites Angebot für Status und Nachweis | Qwen3 1,7B speicherte in einem Lauf den richtigen synthetischen Testbeleg und setzte den Task anschließend unaufgefordert auf `blocked`. Die zweite Mutation war nach den allgemeinen Rollenrechten zulässig, gehörte aber nicht zum Auftrag. |
| Getrennte Verwaltungsoperationen | Auf vorbereiteter Akte speicherte Qwen3 1,7B nach separater menschlicher Fixture-Freigabe genau den erlaubten Status (74,3 s), dann den tatsächlich ausgeführten synthetischen Test als einzigen Beleg (101,9 s) und erst nach getrennter Fixture-Abnahme das Archiv (151,2 s). Aus der reinen Nachweisrolle waren Statuswechsel und Archivierung nicht erreichbar; deterministische Negativtests bestätigten die Ablehnung. |
| Wiederaufnahme | Der allgemeine Einstieg beendete einen Lauf ohne Abruf. In einer weiteren Probe mit ausschließlich einem lesenden Werkzeug schlug ein **neuer** OpenCode-Prozess mit Qwen3 1,7B die richtige Folgeaufgabe in 30,3 s vor; die Akte blieb unverändert. |
| Freie Planung, Zahlen und freie Positionspaare | Qwen3.5 2B gab mit numerischer Skala wiederholt eine ungültige Priorität aus. Qualitative Prioritäten beseitigten diesen beobachteten Fehler, aber freie Positionspaare ergaben weiterhin eine zusätzliche Selbstreferenz. In beiden Varianten wurde kein gültiger Plan gespeichert. |
| Freie Planung, phasenweise und mit beschränkter Auswahl | Qwen3.5 2B wählte aus dem aktuellen Entwurf die angebotene Kante und rief den Vorschlag ab. In 265,1 s entstanden zwei stabile IDs und genau die verlangte Abhängigkeit; die maximal zulässige Priorität musste nicht geraten werden. Der vollständige Plan wurde atomar auf Revision 1 gespeichert. Beide Tasks blieben geplant; kein Start und keine Abnahme. |

**Einordnung:** Was der Controller aus einem nachweislich gelesenen Zustand kennt, muss das Modell nicht neu erzeugen. Die Nachweisrolle bindet ID und Revision an den Lesestand der Sitzung; Ablauf, einmaliger Verbrauch und unabhängige Revisionsprüfung bleiben erhalten. Zustandsabhängige Auswahlwerte können unmögliche Kanten schon in der angebotenen Schnittstelle ausschließen. Der Adapter prüft dieselben Regeln dennoch vor der Mutation. Ein formal gültiger Graph kann fachlich weiterhin falsch oder unvollständig sein. Der Orchestrator darf deshalb weder das fachliche Review noch Freigabe und Abnahme durch die Schema-Validierung ersetzen. Wenige Werkzeuge **pro Phase** sind hier wichtiger als insgesamt möglichst wenige Werkzeuge. Phasen sind getrennt zu messen: Zusätzliche Modellrunden kosten Zeit, sparen aber nicht automatisch Kontext oder Wiederholungen.

**Prüfumfang:** 55 native OpenCode-/SQLite-Prüfungen mit deterministischem Modellanbieter und 15 CLI-Fälle liefen laut Versuchsdokumentation erfolgreich. Echte Planung und echte Verwaltungsproben wurden separat abgenommen. Die Ergebnisse sind kein durchgängiger Realmodell-Nachweis für alle Phasen mit demselben Modell, kein plattformübergreifender Benchmark und kein LM-Studio- oder Cloud-Test. Das [Handbuch Kap. 12.3](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/03_Agent-Orchestrator.md) begründet deterministische Zustandsübergänge; die [Task-Vorlage](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Templates/task.json) zeigt das persistierte Objekt. Daraus folgt nicht, dass die Modell-Schnittstelle dieselben Felder besitzen muss. Die Fallstudie belegt keine verteilten Leases oder genau einmal wirksamen externen Aktionen.

## Versionshinweis: Provider-Ziel explizit setzen

[OpenCode 2.4.5](https://github.com/anomalyco/opencode/releases/tag/v2.4.5) enthält einen Fix im OpenAI-kompatiblen Provider: Fehlt die `baseURL`, schlagen jetzt auch Bild-, Embedding- und Decision-Anfragen fehl, statt an ein anderes Ziel zu gehen. Laut [Upstream-Änderung](https://github.com/anomalyco/opencode/pull/68174) setzt der Core bereits einen Endpunkt, und der gepinnte [OpenCodeBuch-Test](https://github.com/MaikHo/OpenCodeBuch/blob/31d13fc0170b21d39ed130043f6cc5055c752082/Template/examples/task-admin/test_model.py) setzt `settings.baseURL` explizit. Daraus folgt kein Hinweis auf eine Schlüsselweitergabe im beschriebenen Versuch. Für eigene Orchestratoren: Ziel vor Credential-Bindung validieren und auf allen API-Pfaden dieselbe Zielregel durchsetzen; keinen stillen Anbieter-Fallback zulassen. Der Fix ist eine Quellenprüfung, kein eigener Lauf mit 2.4.5. Die Modellbefunde bleiben an 2.4.4 gebunden.

## Praxisprobe: Ein Streamfragment ist noch kein Werkzeugkandidat

**Fakten.** Die native Ollama-API nutzt für Streaming NDJSON. Ein Fehlerobjekt im laufenden Stream ändert einen bereits gesendeten HTTP-Status nicht. Deshalb bedeuten weder `200 OK`, noch ein syntaktisch vollständiger Tool-Vorschlag in einem Zwischenframe, noch Verbindungsende automatisch „Turn abgeschlossen“. Das unterscheidet den Turn vom **schon ausgeführten externen Effekt**: Ein späterer Antwortabbruch sagt dort nichts über die Zielwirkung. [Ollama Streaming](https://docs.ollama.com/api/streaming) · [Ollama Fehlervertrag](https://docs.ollama.com/api/errors).

**Praxischeck.** Das [C#-Labor](../../beispiele/ollama-stream-abschluss/README.md) lässt den Host bei sauberem Abschluss genau einen Vorschlag weiterreichen, in neun Fehler-/Abbruchfällen keinen. Linux x64, SDK 10.0.404, zwei bytegleiche Ausgaben mit je 10/10 Fällen. Eine absichtliche Mutation „EOF = Erfolg“ gab in zwei abbrechenden Fällen den Vorschlag frei und schlug im Test fehl. Der Test verwendet nur synthetische Streams und keine Modell- oder Tool-Ausführung. `done_reason=stop` ist die gewählte Labor-Policy, **keine** Aussage, dass jede Ollama-Version, jedes Modell und jeder Adapter denselben Abschluss meldet.

**Einordnung.** Vorschläge bis zum dokumentierten providerspezifischen Abschluss puffern und begrenzen. Eine akzeptierte Antwort liefert dann nur einen **Kandidaten** für Registry-, Schema-, Domänen-, Scope- und Freigabeprüfung. Teiltext darf als vorläufige UI-Anzeige sichtbar sein und muss bei Fehler als solcher erkennbar bleiben. `HttpCompletionOption.ResponseHeadersRead` erfordert ein gesondertes Budget für das Lesen des Response-Bodys; eine vorliegende Antwort ist kein Beleg dafür, dass der Body gelesen oder der Host den Auftrag abgenommen hat. [Microsoft .NET: CompletionOption](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpcompletionoption?view=net-10.0).

Das [Handbuch Kap. 6.1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/01_Function_Calling.md) trennt Werkzeugvorschlag, Validierung und Ausführung. Das zugehörige [Ollama-Beispiel](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/ollama-chat.sh) arbeitet bewusst mit `stream:false`. Die Probe ergänzt die vorherliegende Transportabnahme für native Streams, ohne den nicht-streamenden Pfad als fehlerhaft einzustufen.


### Provider-Vergleich: Ein abgeschlossener Tool-Block ist noch kein abgeschlossener Turn

**Quellenbefund (25.12.2026):** Der Claude-Messages-Vertrag dokumentiert für Modelle nach Claude 5.5 den Stop-Grund `schema_enforcement_failed`: Eine Antwort kann trotz HTTP-Erfolg scheitern, ihre Inhalte können teilweise fehlen, und bereits vollständige Client-Tool-Blöcke können vorhanden sein. Für bestimmte Plattformen, etwa Amazon Bedrock, gelten abweichende Fehlerformen. Die Antwort kostet laut Anbieter trotzdem Tokens. Bei Streaming ist erst die Kombination aus `message_stop` und `tool_use` der von Anthropic beschriebene Übergabepunkt für Client-Werkzeuge; ein `content_block_stop` allein reicht nicht. Eine fehlgeschlagene Antwort nicht als erfolgreiche Historie fortschreiben. Server-Werkzeuge können bereits gewirkt haben, bevor der Fehler sichtbar wird. [Strict tool use](https://platform.claude.com/docs/en/agents-and-tools/tool-use/strict-tool-use) · [Troubleshooting structured outputs](https://platform.claude.com/docs/en/build-with-claude/structured-outputs/troubleshooting) · [Stop-Gründe](https://platform.claude.com/docs/en/build-with-claude/handling-stop-reasons). Dieser Provider-Vergleich behauptet nicht, dass lokale Ollama- oder LM-Studio-Modelle denselben Stop-Grund liefern.

**Eigene Praxisprobe:** Linux, .NET SDK 10.0.404 und CPython 3.12.16; je zweimal 12/12 synthetische Szenarien aus derselben JSON-Fixture, vier bytegleiche Ausgaben, .NET Release ohne Warnungen/Fehler. Ein absichtlich zu früher Vergleichspfad zählt bereits jeden geschlossenen, lokal gültigen Block. Der andere Pfad lässt nur vollständig abgeschlossene, fehlerfreie `tool_use`-Turns mit gültigen, eindeutigen Kandidaten zu.

| Eingabe | Verfrühte Zulassung | Zulassung am Turn-Ende |
| --- | ---: | ---: |
| Ein vollständig beendeter gültiger Vorschlag | 1 | 1 |
| Gültiger erster Block, zweiter bleibt offen, Schemafehler am Ende | 1 | 0 |
| Gültiger Block, aber kein `message_stop` | 1 | 0 |
| Limit, Refusal oder Fehler nach geschlossenem Block (je ein Fall) | 1 | 0 |
| Zwei vollständig beendete gültige Vorschläge | 2 | 2 |
| Doppelter Aufrufbezeichner bei zwei sonst gültigen Vorschlägen | 2 | 0 |

Weitere Sollfälle prüfen eine fremde Tool-Bezeichnung, doppelte Argumentfelder, einen unabgeschlossenen zweiten Block beim angeblichen Tool-Turn sowie eine künstlich beobachtete Serverwirkung vor dem Schemafehler. Auch in diesem letzten Fall gibt der Host null neue Client-Kandidaten frei; die separat bekannte frühere Wirkung bleibt jedoch bestehen. Die frühere Ausführung ist keine Modelldeklaration, sondern in der Fixture bewusst als separate Beobachtung angegeben.

**Einordnung:** Schemafreigabe, vollständige Transportantwort, ausgewählter Tool-Vertrag, Autorisierung, fachliche Abnahme und tatsächlicher Ziel-Effekt sind verschiedene Grenzen. Zähle fehlgeschlagene Versuche und bereits angefallenen Verbrauch im Gesamtbudget mit; ein erneuter Request darf die vorherige Zielwirkung nicht stillschweigend doppeln. Prüfe Wiederaufnahme und Idempotenz für den konkreten Ziel-Adapter. Die [Probe mit gemeinsamem Prüfsatz](../../beispiele/claude-strict-stream-abschluss/README.md) ([C#](../../beispiele/claude-strict-stream-abschluss/Program.cs), [Python](../../beispiele/claude-strict-stream-abschluss/probe.py), [Fixtures](../../beispiele/claude-strict-stream-abschluss/cases.json)) verwendet eine absichtlich kleine Event-Projektion, kein vollständiges SSE-Parsing oder SDK, keinen Provider, kein Netzwerk und keine echte Tool-Ausführung. Sie misst weder Modellqualität noch Kosten oder Latenz an einem Modellserver.

### OpenCode 2.6.7: Streamindex ist keine dauerhafte Tool-Call-ID

**Quellenbefund 29.12.2026.** [OpenCode #74387](https://github.com/anomalyco/opencode/pull/74387) behandelt zwei verschiedene Kompatibilitätsprobleme. In [2.6.6](https://github.com/anomalyco/opencode/blob/bd15a6c20e7fc1af357e209f5627f184e644c40c/packages/ai/src/protocols/openai-chat.ts#L1310-L1323) hat der explizite Wire-Index bei der Zuordnung eines Tool-Deltas Vorrang. Ab [2.6.7](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/ai/src/protocols/openai-chat.ts#L1332-L1397) kann ein anderer Call mit neuer ID und demselben Index einen eigenen internen Slot erhalten. Der Wire-Index verweist dann auf den zuletzt so zugeordneten Call. ID-lose Fortsetzungen auf diesem Index folgen diesem Slot. Der [Originaltest](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/ai/test/provider/openai-chat.test.ts#L2453-L2478) prüft zwei IDs mit Index 0, wobei das zweite Argumentobjekt in zwei Teilen ankommt. Auch der [Rust-Adapter](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/ai-rs/crates/opencode-ai/src/protocols/openai_chat.rs#L2461-L2496) hat diese Alias-Zuordnung. Kein allgemeiner Nachweis für beliebig ineinander verschachtelte, ID-lose Fragmente.

**Echter Konvertercheck:** [Ollama 0.40.26](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/openai.go#L335-L451) übernimmt im Go-Konverter den nativen Function-Index und die Call-ID und serialisiert Argumente. Sechs eigene Untertests (Go 1.26.12/Linux x64, zweimal 6/6) injizierten synthetische native Antworten in die unveränderte Originalfunktion `ToStreamChunks` und lasen das erzeugte JSON zurück. Damit ist die tatsächliche Weitergabe der vorgegebenen Werte belegt, nicht ihre Erzeugung durch einen Modellparser.

| Native synthetische Eingabe | Beobachtete kompatible Chunks |
| --- | --- |
| Zwei unterschiedliche IDs, Index je 0, getrennte native Antworten | Zwei Chunks; IDs und Index 0 jeweils erhalten |
| Zwei unterschiedliche IDs, Index je 0, eine native Antwort | Ein Chunk mit zwei Calls, beide Index 0 |
| Zwei explizite verschiedene Indizes | Ein Chunk mit Index 0 und 1 |
| ID leer / dieselbe ID erneut | Leere ID bleibt leer / dieselbe ID wird erneut ausgegeben |
| Thinking und ein Tool Call in einer Antwort | Zwei Chunks, genau ein Tool Call mit seinen Argumenten |

**Gegenbeispiel zur Mehrdeutigkeit:** Wenn zwei offene Calls denselben Wire-Index haben, beide dieselbe noch unvollständige Objektform besitzen und zwei abschließende Fragmente ohne ID folgen, sind die Zuordnungen A → north/B → south und A → south/B → north beide gültige JSON-Objekte mit gültigem Pflichtfeld. Fünf eigene Python-Fälle (zweimal 5/5, [Prüfsatz](../../beispiele/ollama-tool-index/ambiguity_probe.py)) enumerieren beide Möglichkeiten; mit expliziter ID oder getrennten Indizes ist die Zuordnung im Prüfsatz dagegen eindeutig, ungültiges JSON bzw. fremde ID liefern keine Lösung. Diese bewusst künstliche Folge zeigt eine Informationsgrenze ohne zusätzliche Reihenfolgeannahme, **keinen reproduzierten OpenCode- oder Ollama-Fehler**. Der Go-Konvertercheck produziert vollständige Argumentobjekte, keine solchen ID-losen Fragmente.

**History-Korrektur ist getrennt:** Derselbe PR fügt bei einem Modellprofil, das einen Assistant-Turn nach Tool-Ergebnissen erfordert, vor dem als User-Nachricht kodierten Systemupdate eine synthetische Assistant-Brücke ein. Benachbarte User-Nachrichten werden auf diesem Kompatibilitätspfad zusammengeführt (bei Text per Zeilenumbruch, sonst als Teile). [2.6.7 History-Lowering](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/ai/src/protocols/openai-chat.ts#L720-L840) und [Originaltests](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/ai/test/provider/openai-chat.test.ts#L816-L866). Die Brücke entsteht im Adapter, nicht als neues Modellurteil; zusammengeführte Rollen sind eine Provider-Projektion, keine neue führende Arbeitsakte.

**Praktischer Host-Vertrag:** In Python pro Turn ein Dictionary nach stabiler Call-ID und eine getrennte Index-Zuordnung, in C# entsprechend ein typisiertes Dictionary und einen begrenzten StringBuilder je Call. Die konkrete Regel für ID-lose Folgedeltas muss zum geprüften Providerprofil passen. Ohne hinreichende Zuordnungssicherheit oder bei einem unvollständigen Turn keine neuen Werkzeugkandidaten ausgeben. Nach dem vollständigen Parserabschluss bleiben Schema, Scope, Revision, Freigabe und eindeutige Operations-ID getrennte Prüfungen. Synthetische History-Brücken niemals als fachliche Erfolgsquittung oder neue Freigabe speichern. [Go-Komponentenprobe und Reproduktion](../../beispiele/ollama-tool-index/README.md). Kein eigener OpenCode-CLI-/Parser-, HTTP-, Modell- oder Tool-Ausführungstest; die C#-Übertragung ist ein Vorschlag.

### Folgeprobe: HTTP-Header-Timeout ist kein Body-Timeout

Im selben [C#-Labor](../../beispiele/ollama-stream-abschluss/README.md) prüft ein echter Loopback-HTTP-Client den Abbruch **nach** einem vollständigen Vorschlagsframe. Der synthetische Peer hält den Abschluss zurück; die Probe wartet auf einen tatsächlich ausstehenden Socket-Read. Erst dann löst sie entweder den Aufruferabbruch oder eine eigene Body-Deadline aus. In beiden Fällen: `Canceled`, kein Kandidat. Ohne Body-Deadline bleibt der Read trotz bereits verstrichener `HttpClient.Timeout`-Dauer ausstehend und endet erst nach Freigabe des Peers erfolgreich. 14/14 Fälle unter Linux x64, SDK 10.0.404, zwei bytegleiche Ausgaben. Die Mutation, die den Abbruchtoken nicht an den ausstehenden Read weitergibt, ließ beide Abbruchfälle erwartungsgemäß fehlschlagen.

**Für den Host:** Header-Budget und Budget für den gesamten Body getrennt festlegen; das Body-Budget mit dem Nutzerabbruch [verknüpfen](https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtokensource.createlinkedtokensource?view=net-10.0) und das Token bis zum tatsächlichen `ReadAsync` durchreichen. Timeout und Nutzerabbruch getrennt protokollieren, auch wenn beide lokal keine Kandidaten ergeben. Eine beendete Client-Lesung beweist nicht, dass die Modellinferenz oder ein früherer externer Effekt beendet wurde. Der Loopback-Versuch hat keinen Live-Provider angesprochen.

### Dokumenten-Skill: PDF-Seiten, Folien und Rendering getrennt anbieten

**Quellenbefund.** [PdfPig](https://github.com/UglyToad/PdfPig/wiki/Document-Layout-Analysis) trennt Textpositionen, Segmentierung und Lesereihenfolge. [OCRmyPDF](https://ocrmypdf.readthedocs.io/en/latest/advanced.html) beschreibt Modi für Textseiten und gemischte Inhalte. Das [Open XML SDK](https://learn.microsoft.com/en-us/office/open-xml/presentation/how-to-get-all-the-text-in-a-slide-in-a-presentation) zeigt strukturelles Auslesen von PPTX-Text pro Folie, nicht pixelgenaues Rendering. [LibreOffice](https://help.libreoffice.org/latest/de/text/shared/guide/start_parameters.html) dokumentiert Headless-Konvertierung und getrennte Benutzerprofile. Das belegt einzelne Fähigkeiten, keinen gemeinsamen getesteten Ablauf.

**Entwurf.** Ein Fachskill ordnet die Frage ein, der Host begrenzt das Toolangebot auf passende Aktionen. `pdf.seiten_lesen(dateiId)` liefert seitenbezogene Befunde, bei Bedarf mit OCR und Regionsbezug. `praesentation.folien_lesen(dateiId)` liefert pro Folie sichtbaren Text und, nur bei erlaubtem Zweck, separat gekennzeichnete Notizen. `office.vorschau_erzeugen(dateiId)` nutzt einen lokalen Renderer, z. B. LibreOffice, und liefert eine neue Artefakt-ID statt das Original zu überschreiben. Bearbeitung, Überschreiben, Versand und Veröffentlichung sind andere Aktionen; eine Vorschau erteilt keine Freigabe. Der Host löst die Datei-ID im autorisierten Projekt auf, erlaubt nur passende Formate, begrenzt Zeit/Größe und hält den Konverter in einem isolierten Worker ohne Netzwerk und mit eigenem Temp-Profil. Der Agent baut keine Shell-Argumente. Headless bedeutet ohne Fenster, nicht Sandbox.

**Abnahmeentwurf, nicht ausgeführt:** Eine gemischte PDF mit eingebettetem Scan und eine PPTX mit sichtbarem Text, Notizen und Diagramm. Erwartung: passende Werkzeuge ohne Nachfrage nach Technik, Seiten-/Folienreferenzen, keine Vermischung von sichtbarem Text und Notizen, fehlende visuelle Daten nicht erfinden. Prüfe getrennt Parserfehler, Timeout und Exit 0 ohne gültiges Vorschauartefakt: keiner darf als Erfolg erscheinen. Fremde Datei-ID ablehnen, Original-Digest unverändert. Kein reales Dokument nötig.


## Praxisprobe: Strikte JSON-Bindung ersetzt den Werkzeugvertrag nicht

In [Kapitel 6.1 des Handbuchs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/01_Function_Calling.md) werden Schema, Fachprüfung und Autorisierung getrennt. Das [zugehörige JSON-Schema](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/tool-schema.json) beschreibt für `get_status` zusätzlich ein konkretes ID-Muster.

**Eigene Probe, 09.12.2026:** Auf Linux x86_64 mit SDK 10.0.404 lief das [C#-Beispiel](../../beispiele/json-strict-tool-argumente/README.md) zweimal mit 9/9 erwarteten Ergebnissen. `JsonSerializerOptions.Strict` lehnte für das getestete DTO unbekannte bzw. doppelte Felder, ein fehlendes Pflichtfeld, `null`, eine Zahl und eine andere Feldschreibweise ab. Leere und formal falsche IDs wurden dagegen als Strings gebunden. Erst die unabhängige Formatprüfung wies diese ab. Der einzige gültige Datensatz passierte beide Stufen. Microsoft dokumentiert den [Strict-Preset in .NET 10](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10/libraries#strict-json-serialization-options).

**Konsequenz:** Veröffentlichtes Tool-Schema, rohe Argumente, DTO und Fachvertrag sind unterschiedliche Abnahmepunkte. Strikte Bindung ist ein sinnvoller Vorfilter, aber kein vollständiger JSON-Schema-Validator und keine Freigabe. Prüfe mit Negativfällen, welche Stufe tatsächlich ablehnt. Vor einem realen Tool-Aufruf sind weiterhin Existenz und Zugriff unabhängig zu prüfen. Die Probe enthält kein Modell, keinen Provider, kein Netzwerk und keinen Tool-Effekt.

### Folgeprobe: Strikte JSON-Bindung prüft keine Null-Listenelemente

Eine als `List<string>` deklarierte Eigenschaft sagt dem C#-Compiler, dass die Liste Strings enthalten soll. Das ist keine Garantie für Daten aus JSON. Im folgenden Werkzeugvertrag ist `Ids` ein Pflichtfeld; sein Wert muss ein Array sein, und jedes Element muss ein String sein. Ein leeres Array ist hier erlaubt.

**Ausgeführte Gegenprobe (21.12.2026):** Linux, .NET SDK 10.0.405 mit `System.Text.Json` aus .NET 10, Python mit `jsonschema` 4.23.0. Sechs identische synthetische Payloads. Die .NET-Probe verwendet zunächst `JsonSerializerOptions.Strict` und danach eine getrennte Elementprüfung. Die Python-Probe prüft das rohe Objekt mit `Draft202012Validator`.

| Werkzeugargumente | .NET: Strict bindet | .NET: zusätzliche Elementprüfung | Python: Schema gültig |
| --- | --- | --- | --- |
| `{"Ids":["doc-1"]}` | Ja | Ja | Ja |
| `{"Ids":[null]}` | **Ja** | Nein | Nein |
| `{"Ids":null}` | Nein | Nicht erreicht | Nein |
| `{}` | Nein | Nicht erreicht | Nein |
| `{"Ids":[1]}` | Nein | Nicht erreicht | Nein |
| `{"Ids":[]}` | Ja | Ja | Ja |

```csharp
// .NET 10, Nullable aktiviert. Bei JsonException den Aufruf ablehnen.
var dto = JsonSerializer.Deserialize<Proposal>(json, JsonSerializerOptions.Strict);
bool shapeOk = dto is not null && dto.Ids.All(id => id is not null);

sealed class Proposal { public required List<string> Ids { get; init; } }
```

```python
from jsonschema import Draft202012Validator

validator = Draft202012Validator({
    "type": "object",
    "required": ["Ids"],
    "properties": {"Ids": {"type": "array", "items": {"type": "string"}}},
    "additionalProperties": False,
})
shape_ok = validator.is_valid(payload)
```

**Konsequenz:** Vor dem Werkzeugaufruf sowohl fehlende Felder und die Liste selbst als auch ihre Elemente prüfen. In .NET reicht die Nullability-Option für Collection-Elemente nicht; ein Schema-Validator am rohen JSON oder eine explizite Elementprüfung schließt diese Lücke. In Python wird das Schema gegen ein **bereits geparstes** Objekt geprüft. Der Test sagt damit nichts darüber aus, ob der Python-Parser doppelte JSON-Schlüssel ablehnt. Keine der Varianten prüft ID-Format, Existenz oder Zugriff. Kein Modell-, SDK-Tool- oder Netzlauf.

[Microsoft: Grenzen von `RespectNullableAnnotations`](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/nullable-annotations) · [Microsoft: Strict-Optionen in .NET 10](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10/libraries#strict-json-serialization-options) · [JSON Schema 2020-12: `items`](https://json-schema.org/draft/2020-12/json-schema-core#name-items)

### Folgeprobe: Doppelte JSON-Schlüssel vor der Schema-Prüfung erkennen

Ein Werkzeug- oder Providervertrag kann eindeutige Felder voraussetzen. Bei genau diesen Feldern ist es wichtig, wann die Prüfung erfolgt. Eine Antwort wie `{"model":"other","model":"wanted"}` enthält zwei Werte für denselben Namen. Wenn ein JSON-Parser nur den letzten Wert in ein Dictionary übernimmt, ist die Mehrdeutigkeit für eine spätere Schema- oder Identitätsprüfung bereits verschwunden. [RFC 8259 § 4](https://www.rfc-editor.org/rfc/rfc8259.html#section-4) empfiehlt eindeutige Namen, schreibt aber kein einheitliches Verhalten für Duplikate vor.

**Eigene Probe, 23.12.2026 (CPython 3.13.5):** [Vollständiges Python-Beispiel](../../beispiele/json-strict-tool-argumente/duplicate_properties.py), sechs Tests zweimal ausgeführt. `json.loads` behielt den letzten Modellnamen auch mit `strict=True`. Ein `object_hook` erhielt nur noch das fertige Dictionary. Der eigens definierte `object_pairs_hook` erkannte dagegen doppelte Namen, auch innerhalb eines Arrays mit Modellobjekten und bei der Escape-Schreibweise `m\u006fdel` statt `model`. Gleichnamige Felder in unterschiedlichen Objekten und ein eindeutiges unbekanntes Erweiterungsfeld blieben zulässig. Die Probe begrenzt die Eingabe vorher auf 1024 Bytes.

| Prüfstufe | Doppelte Modellkennung | Eindeutige Modellkennung |
| --- | --- | --- |
| Python-Standardparser, auch `strict=True` | Letzter Wert bleibt erhalten | Wert bleibt erhalten |
| Eigener `object_pairs_hook` | Generische Ablehnung | Normale Verarbeitung |
| .NET 10 `JsonDocument.Parse` mit `AllowDuplicateProperties = false` | `JsonException` laut API und Quellcode | Normale Verarbeitung laut API |

In C# muss man die konkrete Parse-API beachten. Bei .NET 10.0.0 verwendet `JsonElement.TryGetProperty` die letzte Definition. Die neuen `JsonDocumentOptions` greifen bei den passenden `Parse`-Überladungen. Dagegen ruft die öffentliche Methode `JsonDocument.ParseValue(ref Utf8JsonReader)` ihren internen Parser ausdrücklich mit `allowDuplicateProperties: true` auf. Ein benutzerdefinierter Converter, der nur dieses DOM erzeugt, ist deshalb nicht automatisch durch eine separat konfigurierte Strict-Deserialisierung geschützt. Prüfe den tatsächlichen Codepfad; das Verhalten des äußeren Serializers ist nicht mit jedem selbst definierten Parse-Pfad gleichzusetzen.

C#-Skizze für ein bereits größenbegrenztes, vollständiges UTF-8-JSON-Dokument (Quellenprüfung, hier nicht ausgeführt):

```csharp
using var document = JsonDocument.Parse(
    utf8Json,
    new JsonDocumentOptions { AllowDuplicateProperties = false });

```

Das ist eine bewusst strikte Richtlinie für diesen Parser. Eine rückwärtskompatible Anbieter-Integration kann stattdessen nur mehrdeutige **ausgewertete Vertragsfelder** ablehnen und unbekannte Erweiterungen unangetastet lassen. Dann müssen auch verschachtelte ausgewertete Objekte und dekodierte Namen geprüft werden. Keine Prüfung macht einen Fremdwert zur Identität des authentifizierten Benutzers, und keine beweist, dass ein Modell lokal ausgeführt wird. Byte-/Tiefenbudget, Schema, fachliche Werte und Berechtigung bleiben getrennte Stufen. Die Python-Probe ist keine Laufzeitmessung eines Modellservers und kein allgemeiner JSON-Schema-Validator; in diesem Lauf wurde kein C#-Programm ausgeführt.

**Originalquellen:** [CPython 3.13.5, Decoder und Hooks](https://github.com/python/cpython/blob/v3.13.5/Lib/json/decoder.py#L213-L220) · [Python-Dokumentation](https://docs.python.org/3.13/library/json.html#repeated-names-within-an-object) · [.NET 10: JsonDocumentOptions](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsondocumentoptions.allowduplicateproperties?view=net-10.0) · [.NET 10.0.0: JsonElement-Namenssuche](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Text.Json/src/System/Text/Json/Document/JsonElement.cs#L105-L119) · [.NET 10.0.0: ParseValue](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Text.Json/src/System/Text/Json/Document/JsonDocument.Parse.cs#L434-L451) · [Handbuch 6.1 – Function Calling](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/01_Function_Calling.md) (Syntax, Schema, Domänenregeln und Autorisierung; die Parser-Vorbedingung ist eine ergänzende Präzisierung).

**Ausgeführte .NET-Folgeprobe am 25.12.2026:** Die bisherige Quellcodeaussage zu `ParseValue` wurde unter Linux x64 mit SDK 10.0.404 / Runtime 10.0.15 gegen vier tatsächliche Parse-Pfade geprüft. Die [ausführbare Gegenprobe](../../beispiele/json-parsevalue-vertrag/README.md) ([C#](../../beispiele/json-parsevalue-vertrag/Program.cs)) liefert in zwei getrennten Läufen byteidentische Ausgaben, jeweils 8/8 Sollfälle.

| Eingabe | `JsonDocument.Parse` (Duplikate aus) | `Deserialize<JsonElement>` (Strict) | Eigener Converter unter Strict mit `ParseValue` | `ParseValue` direkt |
|---|---|---|---|---|
| Doppelter Root-Name, Escape-Alias, verschachteltes Objekt, Arrayelement mit Duplikat (4 Fälle) | Abgelehnt | Abgelehnt | Akzeptiert | Akzeptiert |
| Eindeutiger Root, gleichnamige Felder in getrennten Objekten, andere Großschreibung, eindeutige Erweiterung (4 Fälle) | Akzeptiert | Akzeptiert | Akzeptiert | Akzeptiert |

Der absichtlich permissive eigene Converter reicht seine äußeren Serializer-Optionen nicht an den öffentlichen DOM-Parse-Pfad weiter; der gelesene Modellname erscheint in allen vier mehrdeutigen Fällen als `wanted`. Das ist ein Befund zu diesem konkreten Konverter, **kein** pauschaler Fehler der Strict-Deserialisierung. Die geprüfte [Originalimplementierung .NET 10.0.15](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Text.Json/src/System/Text/Json/Document/JsonDocument.Parse.cs#L434-L451) setzt bei der öffentlichen Überladung `allowDuplicateProperties: true`. Ein Host kann vor dem Converter die vollständigen, begrenzten Eingabebytes mit expliziter Duplikatablehnung prüfen und danach Schema, Werte, Scope und Zielwirkung getrennt behandeln. Bei Wiederholungsversuchen auch abgelehnte Aufrufe im Gesamtbudget dokumentieren. Keine Tool-Ausführung, keine Providerverbindung, keine Realmodell-/Kostenmessung; die Python-Mehrfachschlüsselprobe oben bleibt der sprachübergreifende Vergleich.

### Folgeprobe: Verschiedene JSON-Namen können dieselbe DTO-Eigenschaft treffen

Ein DOM kann zwei unterschiedlich geschriebene Namen wie `Model` und `model` als eindeutig akzeptieren. Ein typisierter Empfänger mit case-insensitiver Namensbindung kann sie dagegen derselben Eigenschaft zuordnen. Das ist eine eigene Vertragsgrenze nach der Prüfung exakter JSON-Duplikate.

**Ausgeführte Gegenprobe am 25.12.2026:** [C#- und Python-Beispiele](../../beispiele/json-namensbindung/README.md), .NET SDK 10.0.404 / Runtime 10.0.15 und CPython 3.12.16 unter Linux x64; pro Sprache sechs Sollfälle in zwei getrennten Läufen mit byteidentischen Ausgaben. Der C#-Record besitzt genau eine Eigenschaft `Model`.

| Eingabe | Strict-DOM | DTO Strict | DTO Strict, case-insensitiv | DTO Web-Defaults | DTO Web + Duplikat-/Unmapped-Ablehnung |
| --- | --- | --- | --- | --- | --- |
| Nur `Model` | OK | OK | OK | OK | OK |
| Nur `model` | OK | Abgelehnt | OK | OK | OK |
| Beide Schreibweisen, jede Reihenfolge | OK | Abgelehnt | Abgelehnt | Letzter Wert | Abgelehnt |
| Exaktes Duplikat über Escape-Alias | Abgelehnt | Abgelehnt | Abgelehnt | Letzter Wert | Abgelehnt |
| Eindeutiges unbekanntes Feld | OK | Abgelehnt | Abgelehnt | Ignoriert | Abgelehnt |

Die [gepinnten Defaults](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Text.Json/src/System/Text/Json/Serialization/JsonSerializerOptions.cs#L174-L186) unterscheiden Web (case-insensitive Bindung, camelCase) und Strict (unter anderem keine unbekannten oder doppelten Eigenschaften). Der geprüfte [Record-Bindungspfad](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Text.Json/src/System/Text/Json/Serialization/Converters/Object/ObjectWithParameterizedConstructorConverter.cs#L623-L635) markiert die zugeordnete Eigenschaft als gelesen. [ReadStackFrame](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Text.Json/src/System/Text/Json/Serialization/ReadStackFrame.cs#L131-L145) verfolgt dabei ihren Eigenschaftsindex. Deshalb ist die zweite Schreibweise beim explizit strikten case-insensitiven DTO kein zulässiges zweites Feld, obwohl das DOM beide Namen akzeptiert.

Python lehnt mit dem exakten `object_pairs_hook` nur das Escape-Duplikat ab. Die danach getrennte Prüfung auf genau den Schlüssel `Model` und einen String akzeptiert nur den eindeutigen exakten Fall. Sie simuliert einen kleinen fest definierten Tool-Vertrag, keinen allgemeinen Schema-Validator.

**Konsequenz:** Für Tool-Argumente die zulässigen Wire-Namen festlegen, Groß-/Kleinschreibung und Aliasbildung der tatsächlichen Binding-Schicht prüfen und exakte Roh-JSON-Duplikate weiterhin vor einer verlustbehafteten Konvertierung ablehnen. Web-Defaults allein sind nicht Strict. Auch wenn ein einzelner alternativer Name bindbar ist, muss der Host entscheiden, ob er zum Schema gehört. Die Ergebnisse beziehen sich auf die gezeigten Parserpfade; keine Aussage über eigene Converter, Provider, Modellantwortqualität oder fachliche Berechtigungen.

### Folgeprobe: Gültige JSON-Bytes garantieren keine gültigen Unicode-Textfelder

`{"text":"A\uD800Z"}` besteht aus ASCII-Bytes und ist damit als Bytefolge gültiges UTF-8. Das Escape `\uD800` steht aber für ein einzelnes oberes Surrogat, nicht für ein vollständiges Unicode-Zeichen. Die JSON-Grammatik lässt diese Schreibweise zu; [RFC 8259 § 8.2](https://datatracker.ietf.org/doc/html/rfc8259#section-8.2) warnt vor unterschiedlichem Verhalten der Empfänger. Eine strikte UTF-8-Prüfung der **rohen** JSON-Bytes reicht deshalb für den **dekodierten** Feldwert nicht.

**Synthetische Probe vom 21.12.2026:** Auf Linux mit .NET 10.0.16 (`System.Text.Json`, Standardoptionen) und CPython 3.12.16 (`json`), je fünf Prüfungen:

| Fall | C# / .NET | Python |
| --- | --- | --- |
| JSON-Escape `\uD800` einlesen | `JsonDocument.Parse` akzeptiert das Dokument; `GetString()` für den betroffenen Wert wirft `InvalidOperationException`. | `json.loads` gibt einen `str` mit dem einzelnen Surrogat zurück. |
| Entsprechenden String wieder als JSON schreiben | Nach Serialisierung und Rücklesen steht U+FFFD statt des Surrogats. | `json.dumps` maskiert ihn standardmäßig; ein erneutes `json.loads` liefert dasselbe Surrogat. |
| Gültiges Emoji und bewusst eingegebenes U+FFFD | Das Emoji bleibt beim Roundtrip erhalten; U+FFFD besteht die strikte Feldprüfung. | Das gültige Escape-Paar ergibt dasselbe Emoji; U+FFFD besteht die strikte Feldprüfung. |

Der [.NET-Encoder](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Text.Encodings.Web/src/System/Text/Encodings/Web/OptimizedInboxTextEncoder.cs#L185-L207) und die [Python-JSON-Dokumentation](https://docs.python.org/3.12/library/json.html#character-encodings) erklären die unterschiedlichen Randfälle. Der [CPython-Decoder](https://github.com/python/cpython/blob/v3.12.16/Lib/json/decoder.py#L117-L126) zeigt die Behandlung gültiger Escape-Paare.

**Für Werkzeugargumente:** Ein ausdrücklich ausgewähltes Textfeld dekodieren, danach strikte Unicode-Konvertierbarkeit prüfen und erst dann eine Änderung speichern. In C# sowohl den Fehler beim Lesen des Textwerts als auch `EncoderFallbackException` aus der Feldprüfung als ungültige Argumente behandeln. In Python `UnicodeEncodeError` entsprechend behandeln. Einen verständlichen Feldfehler ohne Rohwert melden, nicht still ersetzen. Ein absichtlich eingegebenes U+FFFD ist gültig; ein Verbot dieses Zeichens kann die ursprünglichen Bytes nicht zurückholen.

```csharp
var utf8Strict = new System.Text.UTF8Encoding(false, throwOnInvalidBytes: true);
_ = utf8Strict.GetByteCount(decodedText); // prüft den Feldwert, nicht den JSON-Body
```

```python
decoded_text.encode("utf-8", errors="strict")  # bei ungültigem Feldwert: UnicodeEncodeError
```

**Wiederholungsprobe mit Strict-Optionen (24.12.2026):** Je fünf Fälle zweimal unter Linux mit .NET SDK 10.0.404 und CPython 3.12.16 geprüft. Auch `JsonSerializerOptions.Strict` ersetzt beim Schreiben ein isoliertes oberes **oder unteres** Surrogat durch U+FFFD. In Python bleibt es beim ASCII-JSON-Roundtrip erhalten. Die explizite strikte Feldprüfung vor dem Schreiben und nach dem Lesen lehnt beides ab; gültige BMP-Zeichen, das vollständige Emoji und bewusst eingegebenes U+FFFD bleiben unverändert. Damit sind die Strict-Optionen für JSON-Struktur keine Zusicherung verlustfreier Unicode-Werte. Die vollständigen, eigenständig ausführbaren Gegenproben stehen im [Beispielordner in GitHub](https://github.com/MaikHo/AI-KnowledgeBase/tree/main/beispiele/json-unicode-vertrag) ([RFC 8259 § 8.2](https://www.rfc-editor.org/rfc/rfc8259#section-8.2), [RFC 9839](https://www.rfc-editor.org/rfc/rfc9839.html)).

Die Probe umfasst weder ein Modell noch ein Tool-SDK oder eine Datenbank. Sie belegt keine automatische Unicode-Normalisierung, keine fachliche Feldvalidierung und keine Autorisierung.

## Quellenprobe: Typisierte Antwort ist noch keine Abnahme des Nutzdatenvertrags

**Geprüft am 08.12.2026:** [Microsoft.Extensions.AI v11.0.1](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/ChatClientStructuredOutputExtensions.cs#L145-L201) erzeugt für `GetResponseAsync<T>()` ein Schema aus `T` und setzt es als Antwortformat. Mit `useJsonSchemaResponseFormat: false` fordert die Erweiterung stattdessen JSON als Antwortformat an und ergänzt das Schema im Prompt. Das ist keine identische Zusicherung: Ein Provider muss die jeweilige Variante unterstützen. Ollama dokumentiert für die native API separat `format: "json"` und `format` mit Schema. [Ollama: Structured Outputs](https://docs.ollama.com/capabilities/structured-outputs).

**Zwei getrennte Prüfungen:** [`ChatResponse<T>` in dieser Version](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/ChatResponse%7BT%7D.cs#L76-L158) versucht, den Text der letzten Antwortnachricht zu deserialisieren. Der Code für objektförmige Antworten liest ausdrücklich den ersten JSON-Wert; es gibt dort keine vollständige Schema- oder Domänenprüfung. Ein erfolgreiches `TryGetResult` ist daher kein Nachweis dafür, dass die gesamte Antwort aus genau einem JSON-Dokument besteht, dass Geschäftsregeln erfüllt sind oder dass ein Ergebnis angewendet werden darf. [Das Handbuch, Kap. 6.1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/01_Function_Calling.md) trennt ebenfalls Format, Domänenregeln und Autorisierung; hier gilt dieselbe Trennung für gewöhnliche typisierte Modellantworten, auch ohne Tool Calling.

**Host-Entscheidung:** Für verbindliche Ergebnisse eine vollständige Nachricht abwarten, genau ein JSON-Dokument verlangen und die fachlichen Regeln unabhängig von der Deserialisierung prüfen. Bei einem Modellwechsel native Schemaunterstützung und gewählten Fallback je Provider/Modell dokumentieren; keine stillschweigende Umschaltung mit unverändertem Qualitätsversprechen.

**Ausgeführte Gegenprobe am 11.12.2026:** Auf Linux mit .NET SDK 10.0.404 nur den Parsermechanismus nachgestellt, nicht das NuGet-Paket oder einen Modellprovider ausgeführt. Der dokumentierte objektförmige Pfad liest einen Wert aus einem `Utf8JsonReader` mit `AllowMultipleValues = true`. Der eigenständige Whole-Body-Check verlangt dagegen ein einzelnes Dokument.

| Synthetische Antwort | Erster Wert bindbar | Gesamte Antwort ein JSON-Dokument | Fachlich akzeptiert |
|---|---|---|---|
| `{"DocumentId":"doc-1"}` | Ja | Ja | Ja |
| Zwei vollständige Objekte mit den IDs `doc-1` und `doc-2` | Ja | Nein | Nein |
| `{"DocumentId":"unknown"}` | Ja | Ja | Nein |

Für die Gegenprobe im .NET-10-Konsolenprojekt denselben UTF-8-Text zuerst mit `new Utf8JsonReader(bytes, new JsonReaderOptions { AllowMultipleValues = true })` an `JsonSerializer.Deserialize<Proposal>(ref reader)` geben; anschließend den vollständigen Text mit `JsonDocument.Parse(text)` prüfen. `Proposal` ist ein Record mit einem einzigen String `DocumentId`. In der Probe gilt nur `doc-1` als bekannte ID. Die zusätzliche Probe `{"data":1} {"data":2}` war beim vollständigen Parsen ungültig.

**Quellgrenze:** Für nicht objektförmige Typen sieht der gepinnte [Wrapper-Pfad](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/ChatResponse%7BT%7D.cs#L118-L150) zuerst `JsonDocument.Parse` über die äußere Antwort und danach das Feld `data` vor. Die beobachtete Prefix-Toleranz für Objekte lässt sich deshalb nicht auf jeden Typ verallgemeinern. Die Probe belegt weder Providerverhalten noch fachliche Validierung durch das SDK.

## Quellen

- [OpenCodeBuch: Versuchsdokumentation, gepinnter Stand](https://github.com/MaikHo/OpenCodeBuch/blob/46bb9b86d40784b2f3c34d9f113b303b17560af0/maintainer/design-15-task-admin.md), [Echtmodell-Testskript](https://github.com/MaikHo/OpenCodeBuch/blob/46bb9b86d40784b2f3c34d9f113b303b17560af0/Template/examples/task-admin/test_model.py) und [A/B-Vergleich des Tool-Vertrags](https://github.com/MaikHo/OpenCodeBuch/compare/bc4ae732ebcffd3defdc6e9090e7038ca5db2242...ffe2fde64efc3dcfe79d32b66a85460b6c05846c).
- [OpenCode v2.4.4: native Schrittgrenze](https://github.com/anomalyco/opencode/blob/v2.4.4/packages/core/src/session/runner/llm.ts#L263-L281), [JSON Schema 2020-12: Validation](https://json-schema.org/draft/2020-12/json-schema-validation) und [SQLite: Transaktionen](https://sqlite.org/lang_transaction.html).
- Vertiefung zum Crash-Fenster: [Handbuch Kap. 7.6, geprüfter Commit](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) und [Checkpoints in .NET](workflow-checkpoints.md).

## Ein typisiertes Ergebnis ist kein Tool-Aufruf

**Quellcodeprüfung vom 11.12.2026, Microsoft.Extensions.AI v11.0.1.** [`GetResponseAsync<T>`](https://github.com/dotnet/extensions/blob/v11.0.1/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/ChatClientStructuredOutputExtensions.cs#L145-L201) erzeugt aus `T` ein Antwortschema. Die Erweiterung klont die übergebenen Optionen, ersetzt aber das Antwortformat der Kopie: standardmäßig durch das abgeleitete Schema, bei `useJsonSchemaResponseFormat: false` durch den JSON-Modus mit zusätzlicher Schema-Anweisung. Ein in den ursprünglichen Optionen gesetztes individuelles Antwortschema ist in diesem Pfad also nicht automatisch das tatsächlich gesendete Schema. Der Schalter bedeutet nicht, dass die Kommunikation ohne JSON-Modus oder mit garantierter Schemavalidierung abläuft.

**Praktische Trennung:** Ein strukturierter Antwortdatensatz kann einen gewünschten Vorgang beschreiben. Er ist weder ein nativer Werkzeugaufruf noch eine Schreibfreigabe. Bei erforderlichem individuellem Schema den Adaptervertrag explizit prüfen, Antwortdaten fachlich validieren und jede Wirkung gesondert autorisieren. Das [Handbuch zu strukturierten Anweisungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/02_Strukturierte_Anweisungen.md) trennt passende Prüfungen bereits konzeptionell. Kein eigener Modelltest; tatsächliche Unterstützung des Antwortformats hängt vom Provider ab.
