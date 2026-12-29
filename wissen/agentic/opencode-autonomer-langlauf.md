---
title: "OpenCode-Langlauf: Wie ein Agent mit einem Startauftrag weiterarbeitet"
kind: guide
updated: 2026-12-29
tags: [opencode, context-engineering, budgets, agentic-ai, evaluation]
description: "Was der SQLite-Versuch zeigt, wie OpenCode lange Sessions organisiert und welche Messwerte für einen Kontextnachweis fehlen."
---

# OpenCode-Langlauf: Wie ein Agent mit einem Startauftrag weiterarbeitet

**Ein Startauftrag ist nicht ein Modellaufruf.** OpenCode kann aus einem Auftrag eine Folge von Modell- und Werkzeugaufrufen machen, Zwischenergebnisse im Projekt ablegen und Arbeit an getrennte Sessions delegieren. Ob der Agent dabei im verfügbaren Kontext bleibt und sinnvoll vorankommt, sind zwei verschiedene Fragen.

## Was der SQLite-Versuch zeigt

Tristan Behrens berichtet, dass Qwen4 35B mit OpenCode im besten Lauf in 236 Minuten eine SQL-Engine gebaut hat. Nach dem Start habe er nicht eingegriffen. Als Setup nennt er `/goal` in der Terminaloberfläche, experimentell aktivierten Code Mode, parallel beauftragte Agenten, eine `AGENTS.md` samt Skill für lange Läufe und einen prüfbaren Auftrag mit echtem SQLite als Referenz. Die Inferenz lief laut ihm bei einem Hosting-Anbieter. Ein eigener Rechner oder ein lokales Inferenz-Setup wurde damit nicht nachgewiesen. [Originalbericht zum SQLite-Versuch][sqlite-post]

Der beste von 15 Läufen habe 253 von 255 zurückgehaltenen Tests und 300 von 300 zuvor ungesehenen Zufallsabfragen bestanden. Zwei Läufe lieferten nach sechs Stunden nichts; die Verteilung der übrigen Ergebnisse geht aus dem Beitrag nicht hervor. Die Quoten beschreiben die gemeldeten Prüfsätze, nicht das vollständige Verhalten von SQLite, etwa bei konkurrierenden Schreibzugriffen, nach einem Absturz oder beim Öffnen bestehender Datenbankdateien. [Originalbericht][sqlite-post], [SQLite-Testdokumentation][sqlite-testing]

Der [Platformer-Versuch desselben Autors][platformer] ist ein zweiter Selbstbericht: eine Hauptsession, vier Agenten, 193 Minuten, 2.347 Quelltextzeilen und 37 Mio. Tokens ohne Aufschlüsselung. Das ist keine kontrollierte Vergleichsmessung zum SQLite-Fall. Beide Berichte lassen weder die höchste Kontextbelegung noch Output-Tokens pro Sekunde ableiten. Codezeilen pro Stunde messen keine Qualität.

## Wer im Langlauf was übernimmt

| Teil | Aufgabe | Was daraus nicht folgt |
| --- | --- | --- |
| **Modell** | Schlägt den nächsten Schritt vor, wertet Ergebnisse aus und entscheidet, wann es erneut einen Test oder ein Werkzeug braucht. | Dauer und Qualität folgen nicht allein aus dem Modellnamen. |
| **OpenCode und `/goal`** | Das Harness führt die Session weiter; die dokumentierte Goal-Funktion lässt einen Reviewer prüfen, ob das Ziel als erreicht gilt. | Der interne Reviewer ist keine unabhängige fachliche Freigabe und kein Zeit- oder Kostendeckel. |
| **Code Mode und Subagenten** | Werkzeuge können kombiniert und Zwischenergebnisse vor der Rückgabe verdichtet werden. Subagenten arbeiten in eigenen Sessions und melden dem Hauptlauf ihre Ergebnisse. | Der Aufwand verschwindet nicht. Die einzelnen Sessions müssen getrennt gemessen werden. |
| **Compaction** | Wenn ein Kontextfenster knapp wird, kann OpenCode älteren Gesprächsverlauf zusammenfassen und neuere Details behalten. | Zusammenfassen ist verlustbehaftet. Es belegt weder, dass es in diesem Versuch passiert ist, noch dass kein Request an die Grenze kam. |
| **Projekt und Abnahme** | Eine dokumentierte Anforderung, Dateistand und Prüfergebnisse geben dem Agenten überprüfbare Anhaltspunkte. Zurückgehaltene Fälle prüfen das Ergebnis unabhängig von der Selbstmeldung. | Das Repository ist nur dann ein Wiederanlaufpunkt, wenn ein brauchbarer Arbeitsstand tatsächlich gespeichert und beim Weiterarbeiten gelesen wird. |

Das Diagramm erklärt das **Arbeitsprinzip**, nicht den beobachteten Ablauf der 236 Minuten. Die aktuelle Dokumentation beschreibt die Funktionen; der Autor nennt OpenCode ab 2.4.3 für sein Setup. Ohne Laufprotokoll lässt sich nicht prüfen, welche Einstellungen und internen Übergänge im konkreten Lauf wirksam waren. [OpenCode-Changelog][goal], [Werkzeuge und Subagenten][tools], [Compaction][compaction]

```mermaid
flowchart TD
  A["Startauftrag und überprüfbares Ziel"] --> B["OpenCode führt die Session fort"]
  B --> C["Modell plant den nächsten Schritt"]
  C --> D["Werkzeuge oder getrennte Subsessions"]
  D --> E["Zwischenstand und Prüfergebnisse"]
  E --> F{"Weiterarbeiten nötig?"}
  F -->|Ja, Kontext wird knapp| G["Älteren Gesprächsverlauf zusammenfassen, falls aktiviert"]
  G --> B
  F -->|Ja, Kontext reicht| B
  F -->|Nein| H["Ergebnis separat abnehmen"]
```

Auch ohne Diagramm: Der Agent arbeitet nach dem Start in Schleifen weiter. Werkzeugergebnisse oder Meldungen aus Subsessions gehen zurück in den Hauptlauf. Bei Bedarf kann ältere Unterhaltung verdichtet werden; gespeichert wird der belastbare Arbeitsstand besser außerhalb des Gesprächs. Die eigentliche Abnahme bleibt von der Modellmeldung getrennt.

## Wie man die Kontextfrage belastbar beantwortet

Die 665 Mio. Tokens aus dem SQLite-Bericht sind eine **Summe über den Lauf**, nicht die höchste Belegung eines Requests. Älterer Kontext kann in mehreren Aufrufen erneut auftauchen, gegebenenfalls aus dem Prompt-Cache. Ob ein Token in der Summe einmal oder wiederholt gezählt wurde, lässt der Beitrag offen. Ohne Logs bleiben auch Compaction, Kontextfehler und Wiederaufnahme offen.

| Messbereich | Für jeden Lauf festhalten |
| --- | --- |
| **Pro Anfrage** | Modell, tatsächlich konfiguriertes Eingabelimit, Input inklusive Tool-Schemas, aufgeschlüsselte Cache-Hits, Output und Reasoning soweit messbar. Höchsten Input und verbleibende Reserve pro Session berichten. |
| **Hauptlauf und Subsessions** | Session-/Parent-ID, Run-Zeit, Modellturns, Tool-Aufrufe, Länge der Werkzeugausgaben, Wartezeiten und Tests einschließlich Browserchecks. Cache-Hits nicht nochmals zur Gesamtsumme addieren, wenn sie im Input schon enthalten sind. |
| **Kontextübergänge** | Zeitpunkt und Ergebnis jeder Compaction, Anfragegröße davor/danach, Ablehnungen durch den Anbieter, interne Wiederholungen und die Quelle, aus der ein Lauf seinen Arbeitsstand wiederherstellte. |
| **Auftragsabschluss** | Fester Auftrag, Abbruchgrenze und unabhängige Prüffälle vorab; pro Lauf erfolgreich, unvollständig, angehalten oder fehlgeschlagen ausweisen. Neben dem besten Lauf die Verteilung aller Versuche zeigen. |

Für einen übertragbaren Versuch würde ich zuerst einen kleinen Auftrag mit eindeutiger Abnahme und künstlichen Daten wählen. Danach dieselbe Modellvariante und Quantisierung, Provider, Hardware und OpenCode-Version für alle Wiederholungen dokumentieren. Eine zweite Variantenreihe kann eine einzige zulässige Einstellung ändern. Erst dann lohnt sich eine Aussage darüber, was Code Mode oder Compaction im eigenen Workflow wirklich gebracht haben. Es wurde für diesen Artikel kein Modelllauf durchgeführt.

**Quellencheck vom 13.12.2026:** Die [Qwen-Modellkarte](https://huggingface.co/Qwen/Qwen4-35B-A3B#model-overview) nennt für das Modell 1.048.576 Kontexttokens. Das ist weder das Eingabelimit des Hosters noch die belegte Belegung eines Requests im Versuch. In der [aktuellen OpenCode-Dokumentation][compaction] zählt bei zwei gesetzten Limits für die Compaction das kleinere aus `limit.input` und `limit.context`. Bei einem manuell angestoßenen Compaction-Aufruf belegt die API-Antwort nur die Annahme. Für die Zählung tatsächlich abgeschlossener Zusammenfassungen sind die zugehörigen Ereignisse maßgeblich; die dokumentierten `session.compaction.*`-Ereignisse sind dafür ein möglicher Nachweis. Das beschreibt die aktuell öffentlich dokumentierte Schnittstelle, nicht nachträglich die Ereignisse aus dem SQLite-Lauf oder den Funktionsumfang von 2.4.3.

## Ein fortsetzbares Skript ist kein unbegrenzter Modellkontext

**Versionierter Quellencheck: OpenCode v2.4.6, 10.12.2026.** [OpenCodes Werkzeugdokumentation](https://opencode.ai/docs/tools/#execute) beschreibt, dass `execute` mehrere Werkzeugaufrufe und die Aufbereitung ihrer Zwischenwerte zusammenfassen kann. Nur benötigte Ergebnisse an das Modell zurückzugeben spart potenziell Kontext; welche Menge ein konkreter Langlauf tatsächlich sparte, ist damit nicht gemessen. Die [Context Compaction im Handbuch](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/04_Context_Compaction.md) betrifft dagegen den Gesprächsinhalt, nicht den Zustand des Skripts.

Die [Code-Mode-Bibliothek am selben Tag](https://github.com/anomalyco/opencode/blob/v2.4.6/packages/codemode/README.md#suspending-and-resuming-a-run) beschreibt einen dritten Mechanismus: Skriptzustand anhalten und auf demselben Versionsstand fortsetzen. Ein gewöhnlicher laufender Host-Aufruf kann das Anhalten verhindern. Für einen ausdrücklich wiederholbaren Aufruf dokumentiert die Bibliothek die erneute Ausführung mit demselben Schlüssel; bei einem dauerhaften Job wird nach abgeschlossenem Start anhand gespeicherter Job-Daten wieder angeknüpft. Ein gespeicherter Schlüssel beweist nicht, dass die Wirkung am Ziel nur einmal eintrat. In einem späteren Versuch getrennt erfassen: gefilterte Werkzeugergebnisse, Änderungen am Gesprächskontext, tatsächliche Skript-Wiederaufnahme und die am Ziel bestätigte Wirkung. Die Bibliotheksdokumentation belegt nicht, dass diese Mechanismen im SQLite- oder Platformer-Bericht genutzt wurden. Kein eigener Modell- oder Wiederaufnahmetest.

## Wenn der Ziel-Reviewer selbst ans Kontextlimit stößt

In OpenCode **2.6.3** kann nicht nur der Arbeitsschritt, sondern auch die Prüfung von `/goal` zu viel Kontext für ihren eigenen Modellrequest benötigen. Meldet dieser **Reviewer** einen Kontext-Overflow, fordert das [Harness einmal eine Compaction für dieselbe Zielrevision an](https://github.com/anomalyco/opencode/blob/af61279cc079a90a911258eea4d20790a4ad2ac7/packages/core/src/plugin/goal.ts#L222-L242). Kommt beim nächsten Review derselben Revision wieder ein Overflow, pausiert es das Ziel. Der Quellcode der [Upstream-Tests](https://github.com/anomalyco/opencode/blob/af61279cc079a90a911258eea4d20790a4ad2ac7/packages/core/test/plugin/goal.test.ts#L695-L718) zeigt mit simulierten Modellantworten den Gegenfall: Der zweite Review liefert nach der Komprimierung ein Urteil. Ein [separater Test](https://github.com/anomalyco/opencode/blob/af61279cc079a90a911258eea4d20790a4ad2ac7/packages/core/test/plugin/goal.test.ts#L811-L831) erwartet dagegen nach erneutem Overflow den Status `paused`.

Das ist **nicht** der normale Kontextgrenzwert eines Arbeitsschritts. Für eine Messung deshalb Arbeitsrequest, Reviewer-Request und Compaction getrennt kennzeichnen. `paused` nach zweimaligem Overflow heißt weder „Auftrag endgültig fehlgeschlagen“ noch „automatisch wieder angelaufen“. Und `complete` nach dem Modellurteil heißt nicht, dass die vereinbarten Tests tatsächlich grün sind. Beides mit dem konkreten Anfrageergebnis, der Zielrevision und dem versionierten Arbeitsstand abgleichen.

Zwei weitere Grenzen: [Nach einer Compaction](https://github.com/anomalyco/opencode/blob/af61279cc079a90a911258eea4d20790a4ad2ac7/packages/core/src/plugin/goal.ts#L278-L297) kann OpenCode das aktive Ziel erneut in den Verlauf einfügen, wenn der Zielblock im rekonstruierten Kontext fehlt. Im [geprüften Idle-Pfad nach einem Serverneustart](https://github.com/anomalyco/opencode/blob/af61279cc079a90a911258eea4d20790a4ad2ac7/packages/core/src/plugin/goal.ts#L191-L215) wird ein noch als aktiv gespeichertes Ziel dagegen pausiert. Das Ziel im Verlauf ist keine Ausführungsgarantie. Quellenprüfung des gepinnten Tags; die Upstream-Tests wurden hier gelesen, nicht ausgeführt. Keine Aussage über die tatsächlichen SQLite- oder Platformer-Läufe.

## OpenCode 2.6.7: Automation-Aufträge nach Compaction sind keine neuen Aufträge

**Quellenstand 28.12.2026.** In automatisierten Langläufen ist besonders wichtig, welcher Text der eigentliche Arbeitsauftrag ist. Im veröffentlichten [Tag v2.6.7](https://github.com/anomalyco/opencode/tree/e78283a2217c8c7501c5b45a4687ab1781f8e8c2) legt OpenCode einen zur Session zugestellten Automation-Auftrag als synthetische Nachricht mit `metadata.source = "automation"` und eigenem Nachrichtenbezug an; in den Metadaten stehen unter anderem Automation-ID und Laufnummer. Siehe [Zustellpfad](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/automation.ts#L726-L749). Der [LLM-Nachrichtenadapter](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/session/runner/to-llm-message.ts#L373-L390) übersetzt auch andere synthetische Nachrichten zur Modellrolle `user`. Allein diese Rolle unterscheidet also keinen Arbeitsauftrag von anderem Kontext.

Der Unterschied zeigt sich in zwei Compaction-Pfaden. In [2.5.1](https://github.com/anomalyco/opencode/blob/d98c6c183c72d0f9aa66108721b2a27c04936df2/packages/core/src/session/compaction.ts#L1089-L1110) suchte der Summary-Tail bei vollständig passendem jüngeren Verlauf nach der letzten echten User-Nachricht; auch die Auswahl für die [native Trigger-Compaction](https://github.com/anomalyco/opencode/blob/d98c6c183c72d0f9aa66108721b2a27c04936df2/packages/core/src/session/compaction.ts#L1164-L1178) berücksichtigte nur echte User-Nachrichten. In 2.6.7 zählt die [neue Task-Input-Klassifikation](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/session/compaction.ts#L1103-L1135) zusätzlich synthetische Nachrichten mit genau dieser Automation-Herkunft dazu. Andere synthetische Hinweise werden dadurch nicht zu Aufträgen.

| Pfad in 2.6.7 | Was tatsächlich erhalten werden kann | Grenze |
| --- | --- | --- |
| OpenCode-Summary | Passt der gesamte betrachtete Verlauf in das Keep-Budget und gibt es vorherige Einträge, kann der jüngere wortnahe Ausschnitt am letzten Task Input beginnen. | Wenn der volle Verlauf nicht passt, entscheidet zuerst das Tokenbudget; bei nur einem Austausch kann alles zusammengefasst werden. Kein garantierter wortgetreuer Auftrag im Tail. |
| Native **Trigger**-Compaction | [Neueste ganze Task-Input-Nachrichten im Keep-Budget](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/session/compaction.ts#L1179-L1195) werden vor den vom Provider gelieferten Checkpoint gestellt. | Ist die neueste Nachricht allein größer als das Budget, ist auch ein leerer Retention-Tail möglich. Keine automatische Auftragswiederholung. |
| Native **Endpoint**-Compaction | [Separater Codepfad](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/session/compaction.ts#L625-L644) verwendet den vom Provider gelieferten Ersatzkontext. | Die explizite Retention-Regel des Trigger-Pfads lässt sich darauf nicht pauschal übertragen. |

Der [Original-Regressionsfall](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/test/session-native-compaction.test.ts#L245-L269) prüft in einer Test-Fixture den Auftrag eines reinen Automation-Laufs vor dem nativen Checkpoint sowie separat das Auslassen eines synthetischen Shell-Hinweises; die Upstream-Tests wurden hier gelesen, nicht ausgeführt. **Eigene synthetische Probe:** [Python-Prüfsatz](../../beispiele/opencode-compaction-task-input/probe.py), Start `python3 beispiele/opencode-compaction-task-input/probe.py` im Repository. Sechs unabhängige Fälle zweimal erfolgreich: Automationsauftrag ohne User-Text, explizite Herkunft, Budget-/Übergrößenfälle, letzter Task Input im Summary-Tail und nur ein Austausch. Die vorgegebenen Gewichte sind keine Tokenmessung; die Probe modelliert nur die Klassifikation und Auswahlgrenzen, nicht die tatsächliche OpenCode-Ausführung, Retention von Anhängen oder Qualität der Summary.

**Praktische Folgerung:** Speichere Auftrags-ID, Lauf-ID, Auftragstext, Akzeptanzkriterien und bestätigten Fortschritt unabhängig vom Gesprächskontext. Prüfe bei einem autonomen Langlauf nach jeder Compaction, welcher konkrete Auftrag noch repräsentiert ist, ob der nächste Schritt auf bereits bestätigter Arbeit aufsetzt und ob die Fachprüfung vorliegt. Ein Automation-Label ist eine interne Herkunftsangabe, keine eigenständige Autorisierung für Tool-Aufrufe; weder vorhandene Textreste noch ein fertiger Checkpoint beweisen Wiederanlauf nach Prozessende, Exactly-once oder Abschluss. Für einen Vergleich die tatsächlich wirksame Compaction-Schwelle und den Run-Progress getrennt protokollieren: `compaction.buffer` reserviert **freien** Kontext, nicht verwendeten Kontext; siehe die [versionsgebundene Erläuterung](coding-harness-erinnerung-nachweis-freigabe.md#opencode-v2-compact-behält-die-session-id). Kein neues Modell, kein lokaler oder externer Provider-Lauf, keine Änderung an einer produktiven OpenCode-Konfiguration.

## OpenCode 2.6.7: Subagent-Join ist keine fachliche Abnahme

**Quellenstand 29.12.2026, OpenCode v2.6.7, Commit `e78283a2217c8c7501c5b45a4687ab1781f8e8c2`.** Ein Subagent hat „fertig“ geschrieben. Sein Kind führt aber noch einen Test aus oder die Rückmeldung des Tests wurde noch nicht verarbeitet. Wann darf der übergeordnete Lauf die Antwort lesen?

OpenCode hat dafür den experimentellen Schalter `subagent_join` (nicht dasselbe wie `full_codemode` oder `codemode_agents`). Ohne explizite Einstellungen ist er laut [versionsgebundener Flag-Auflösung](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/flag/resolve.ts#L13-L66) in lokalen/dev-Builds an und in Release-Builds aus. [Schalterliste und Ausnahmen](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/schema/src/config/flag.ts#L22-L31) sowie [opt-in-/local-only-Listen](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/schema/src/config/flag.ts#L59-L65) zeigen, dass dieser Schalter nicht in einer der beiden Sondergruppen steht. Expliziter Umgebungswert beziehungsweise Wildcard haben vor der Konfiguration Vorrang; die effektiven Einstellungen eines einzelnen Laufs sind deshalb separat zu prüfen. Das ist keine Aufforderung, experimentelle Flags pauschal einzuschalten.

Bei aktiviertem Join unterscheidet der [gemeinsame Blocking-Pfad](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/session/background.ts#L211-L255) im betrachteten Session-Unterbaum:

| Beobachtung | Was für einen normal beendeten Turn noch offen ist |
| --- | --- |
| Ein zugeordneter Hintergrundjob wurde noch nicht quittiert. | Der Join wartet nicht nur auf laufende Prozesse, sondern auch auf die Verarbeitung der Rückmeldung. Persistent markierte Shell-Jobs werden dabei ausgenommen. |
| Eine zustellbare Nachricht wartet im Inbox-Pfad. | Der nächste Verarbeitungsschritt kann noch fehlen. |
| Ein nicht stoppender Nachfahre ist aktiv und nicht als abgebrochen verfolgt. | Der Join betrachtet nicht nur den unmittelbaren Subagent. |
| Keine dieser Blockaden mehr vorhanden. | Die Laufzeit kann den Abschluss melden; das Ergebnis muss der Host trotzdem fachlich prüfen. |

Der [Code-Mode-Wartepfad](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/tool/plugin/codemode-agents.ts#L245-L341) wartet ereignisorientiert auf Quittierungen bzw. aktive Sessions, stößt passende Inbox-Verarbeitung an und kennt im Join-Loop keine feste Rundenzahl. Nicht jeder Inbox-Eintrag ist tatsächlich verarbeitbar (z. B. bereits geschlossene Worker). Es gibt getrennte Fehler- und Stop-Pfade. Ein vergessenes laufendes Kind kann daher auch lange binden; der Join ersetzt keine Zeit- oder Budgetpolitik. Bei `worker.ask()` wird ein [Cursor vor dem jeweiligen Aufruf](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/tool/plugin/codemode-agents.ts#L688-L733) erfasst, um abschließende Texte dieses Aufrufs von älteren Antworten zu trennen. Auch bei erneuten `agent()`-Versuchen wird [am jeweiligen Aufgabenprompt verankert](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/tool/plugin/codemode-agents.ts#L507-L543). Das beweist allein weder genau einmal ausgeführte externe Aktionen noch die Vollständigkeit des fachlichen Ergebnisses.

**Entscheidender Gegenbefund aus den Originaltests:** Der [Held-Report-Test](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/test/subagent-report.test.ts#L599-L661) hält einen normalen Kinderabschluss zurück, solange ein zugeordneter Shell-Job offen ist. Der Test bricht diesen Shell-Job anschließend still ab. Der Parent bekommt danach dennoch genau einen Subagent-Report mit `state="completed"` und den Abschlussnachrichten beider Turns. Das ist ein erfolgreiches Settlement des Subagent-Reports, **kein Nachweis eines erfolgreichen Shell-Tests**. Ein [separater Originaltest](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/test/subagent-report.test.ts#L664-L701) erwartet bei einer persistent markierten Shell sofort einen abgeschlossenen Report, obwohl dieser Shell-Job noch läuft. Unter Join wird die vorherige Liste „noch laufende Hintergrundarbeit“ in [der Report-Erzeugung](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/session/subagent-completion.ts#L84-L107) nicht mit ausgegeben. Ein anderer [Code-Mode-Originaltest](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/test/codemode-agents-e2e.test.ts#L1163-L1208) zeigt die Ausnahme beim Schließen eines Agenten und dass vor der strukturierten Ausgabeprüfung auf die relevante Hintergrundarbeit gewartet wird. Die Lebensdauer einer persistenten Shell hängt somit vom Besitz-/Schließpfad ab, nicht bloß vom Status des Reports.

**Praktische Gegenprobe (eigenes synthetisches Host-Modell):** [Python-Prüfsatz](../../beispiele/opencode-subagent-join/probe.py), neun Fälle zweimal mit Python 3.12.16 erfolgreich. Er trennt die Laufzeit-Ruhe im definierten Scope von der fachlichen Annahme. Der Abbruch eines benötigten, quittierten Testjobs entfernt das Wartehindernis, erfüllt jedoch nicht die Sollmenge der erfolgreichen und unabhängig verifizierten Schritte. Ein unabhängiger Job blockiert in der Probe nicht; ein fehlender Nachweis lässt die fachliche Abnahme scheitern, auch wenn Join beendet ist. Ausführen: `python3 beispiele/opencode-subagent-join/probe.py`. Das ist ein synchrones, vorgegebenes Zustandsmodell, kein OpenCode-Lauf und keine Messung der tatsächlichen Job-/Inbox-Races, Prozesswiederaufnahme, Modellqualität oder Token-Ersparnis. Die Originaltests wurden als Quelltext gelesen, nicht ausgeführt.

Für einen eigenen Orchestrator bedeutet das: Auftragskriterien, zugeordnete Job-IDs, quittiertes Ende, Exitcode/Abbruch, geprüfte Artefakte und fachliches Votum getrennt speichern. Eine persistente Hilfsshell braucht ihre eigene Lebensdauer/Readiness-Prüfung. Strukturierte Felder allein sind noch keine unabhängige Evidenz. Erst nach fachlicher Überprüfung den Auftrag schließen und abhängige Schritte zulassen. Der [Handbuch-Abschnitt 12.3 zum Agent-Orchestrator](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/03_Agent-Orchestrator.md#L34-L42) fordert bereits den akzeptierten Vorgängerzustand, Idempotenz und Prüfungen auf doppelte Wirkungen; dieser Gegenbefund konkretisiert dessen Abnahmelogik, ohne ihr zu widersprechen. Weiterführend: [Agentenparallelität und fachlicher Abschluss](agentenparallelitaet-und-fachlicher-abschluss.md).

## Nutzen für OpenCode-Projekte

Für das **OpenCodeBuch** eignet sich daraus eine Mess-Checkliste zur Compaction: modellseitiges Fenster, konkrete Provider-/Konfigurationsgrenze, abgeschlossene Zusammenfassung und höchste Anfragebelegung getrennt protokollieren. Die beiden Selbstberichte eignen sich als Beispiele für offene Messfragen, nicht als reproduzierbare Anleitung. Ins technische Handbuch gehört die Trennung von **Ziel, Kontext pro Anfrage, Run-Budget und Abnahme**. Ein Team kann `/goal` auf einer isolierten Aufgabe erproben und die Sessiondaten gegen den tatsächlichen Arbeitsstand im Repository prüfen. Experimentelle Einstellungen sollten weder ein Default noch eine stillschweigende Erweiterung der Werkzeugrechte sein. Eine erfolgreich erzeugte Demo ist keine Produktionsfreigabe. Ergänzend: [Kontext- und Run-Budgets](kontext-und-run-budgets.md), [Checkpoints und Wiederanlauf](workflow-checkpoints.md) und [Kontextverwaltung im technischen Handbuch](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/03_Kontextverwaltung.md).

## Quellen

- [Tristan Behrens: SQLite-Versuch][sqlite-post] und [Platformer-Versuch][platformer] (Selbstberichte, geprüft am 10.12.2026).
- [OpenCode-Changelog][goal], [OpenCode-Werkzeuge][tools], [OpenCode Compaction][compaction] und [Qwen4-35B-A3B-Modellkarte](https://huggingface.co/Qwen/Qwen4-35B-A3B).
- [How SQLite Is Tested][sqlite-testing] (Referenz für den Umfang systematischer Datenbanktests, nicht die Quelle der gemeldeten Testzahlen).

[sqlite-post]: https://de.linkedin.com/posts/dr-tristan-behrens-734967a2_%CE%B5%E1%BD%95%CF%81%CE%B7%CE%BA%CE%B1-ich-habs-gepackt-ich-habe-eine-activity-7536415835704287233-0n5-
[platformer]: https://de.linkedin.com/posts/dr-tristan-behrens-734967a2_qwen4-35b-a3b-plus-opencode-plus-codemode-activity-7536474582837489664-s1yb
[goal]: https://opencode.ai/changelog
[tools]: https://opencode.ai/docs/tools/
[compaction]: https://opencode.ai/docs/compaction/
[sqlite-testing]: https://www.sqlite.org/testing.html
