---
title: "Tool Calling mit kleinen lokalen Modellen: Werkzeugverträge und Fehlergrenzen"
kind: guide
updated: 2026-12-07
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


### Folgeprobe: HTTP-Header-Timeout ist kein Body-Timeout

Im selben [C#-Labor](../../beispiele/ollama-stream-abschluss/README.md) prüft ein echter Loopback-HTTP-Client den Abbruch **nach** einem vollständigen Vorschlagsframe. Der synthetische Peer hält den Abschluss zurück; die Probe wartet auf einen tatsächlich ausstehenden Socket-Read. Erst dann löst sie entweder den Aufruferabbruch oder eine eigene Body-Deadline aus. In beiden Fällen: `Canceled`, kein Kandidat. Ohne Body-Deadline bleibt der Read trotz bereits verstrichener `HttpClient.Timeout`-Dauer ausstehend und endet erst nach Freigabe des Peers erfolgreich. 14/14 Fälle unter Linux x64, SDK 10.0.404, zwei bytegleiche Ausgaben. Die Mutation, die den Abbruchtoken nicht an den ausstehenden Read weitergibt, ließ beide Abbruchfälle erwartungsgemäß fehlschlagen.

**Für den Host:** Header-Budget und Budget für den gesamten Body getrennt festlegen; das Body-Budget mit dem Nutzerabbruch [verknüpfen](https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtokensource.createlinkedtokensource?view=net-10.0) und das Token bis zum tatsächlichen `ReadAsync` durchreichen. Timeout und Nutzerabbruch getrennt protokollieren, auch wenn beide lokal keine Kandidaten ergeben. Eine beendete Client-Lesung beweist nicht, dass die Modellinferenz oder ein früherer externer Effekt beendet wurde. Der Loopback-Versuch hat keinen Live-Provider angesprochen.

## Quellen

- [OpenCodeBuch: Versuchsdokumentation, gepinnter Stand](https://github.com/MaikHo/OpenCodeBuch/blob/46bb9b86d40784b2f3c34d9f113b303b17560af0/maintainer/design-15-task-admin.md), [Echtmodell-Testskript](https://github.com/MaikHo/OpenCodeBuch/blob/46bb9b86d40784b2f3c34d9f113b303b17560af0/Template/examples/task-admin/test_model.py) und [A/B-Vergleich des Tool-Vertrags](https://github.com/MaikHo/OpenCodeBuch/compare/bc4ae732ebcffd3defdc6e9090e7038ca5db2242...ffe2fde64efc3dcfe79d32b66a85460b6c05846c).
- [OpenCode v2.4.4: native Schrittgrenze](https://github.com/anomalyco/opencode/blob/v2.4.4/packages/core/src/session/runner/llm.ts#L263-L281), [JSON Schema 2020-12: Validation](https://json-schema.org/draft/2020-12/json-schema-validation) und [SQLite: Transaktionen](https://sqlite.org/lang_transaction.html).
- Vertiefung zum Crash-Fenster: [Handbuch Kap. 7.6, geprüfter Commit](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) und [Checkpoints in .NET](workflow-checkpoints.md).
