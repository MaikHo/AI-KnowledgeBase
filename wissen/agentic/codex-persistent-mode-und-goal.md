---
title: "Codex: Persistent Mode, Goal Mode und Wiederanlauf"
kind: guide
updated: 2026-12-14
tags: [codex, automation, workflow, checkpoint]
---

# Codex: Persistent Mode, Goal Mode und Wiederanlauf

Nach der [OpenAI-Dokumentation](https://learn.chatgpt.com/docs/long-running-work?surface=app) kann Codex mit GPT-6.3 Astra in Persistent Mode in demselben Turn mehrere Arbeitsschritte ausführen, Rückmeldungen einarbeiten und ohne neuen Prompt weiterarbeiten. Das ist eine dokumentierte Produktfunktion. Es belegt nicht, dass eine beliebige Aufgabe erfolgreich endet oder einen Absturz des Rechners übersteht.

| Frage | Dokumentierter Stand |
| --- | --- |
| Wie startet ein unterstützter Desktop-Run? | In der ChatGPT-Desktop-App unter **Settings → General** den standardmäßig ausgeschalteten Modus aktivieren, GPT-6.3 Astra und das ∞-Symbol wählen. Auf unterstützten Modellen schalten auch `/persistent` und `/goal` den Modus ein. Der Reasoning-Aufwand ist dabei festgelegt. |
| Was macht `/goal` ohne Persistent Mode? | Es startet Goal Mode in der Desktop-App, CLI oder IDE-Erweiterung. Gleicher Befehl, anderer Laufmodus. Die tatsächliche Anzeige prüfen, nicht vom Befehl auf den Modus schließen. |
| Was bedeutet **Resting**? | Zwischen Prüfungen fallen laut OpenAI keine Modell-Tokens an. Beim Aufwachen, Prüfen und Handeln wieder schon. Das ist keine Aussage über Strom, Rechnerlast, Kosten externer Tools oder darüber, dass ein Arbeitsprozess einen Neustart überlebt. |
| Bekommt Codex dadurch mehr Rechte? | Nein. Die üblichen Berechtigungen und Freigaben bleiben bestehen. Manche Aufgaben verbrauchen im Modus mehr Tokens und erreichen die Nutzungslimits früher. |

## Rechner, Chat und gemeinsames Schreibziel trennen

Die [OpenAI-Dokumentation zu längeren Läufen](https://learn.chatgpt.com/docs/long-running-work?surface=app) trennt gehostete Arbeit im Web von lokalen Läufen in Desktop-App, CLI und IDE. Für lokale Mac-Läufe empfiehlt sie, den Ruhezustand während der Ausführung zu verhindern. Für Goal Mode rät sie bei erwartetem Verbindungsverlust zum Pausieren und späteren Fortsetzen. Das ist keine Garantie für einen automatischen Neustart oder für das Fortsetzen einer unterbrochenen Tool-Aktion.

Für unabhängige parallele Arbeiten empfiehlt OpenAI getrennte Chats und lokale Git-Worktrees. Damit sind die lokalen Checkouts getrennt, aber nicht automatisch ein gemeinsam beschriebenes Ziel. **Praxisregel:** Wenn zwei Runs dieselbe Tabelle lesen, kann das parallel sinnvoll sein. Sollen beide dieselbe Zeile ändern, leg fest, welcher Run sie schreiben darf, oder führe die Änderungen nacheinander aus. Der Nachweis für eine gespeicherte Änderung ist der zurückgelesene Zielstand, nicht die bloße Anzeige, dass ein Run weiterläuft.

Quellenprüfung am 14.12.2026 (Abschnitte zu Web-Arbeit, Goal Mode und parallelen Goals); kein Rechnerneustart oder paralleler Produktlauf getestet.

## Ein Auftrag, den man später abnehmen kann

> Bearbeite Issue #42 auf einem Arbeitsbranch. Erhalte das Verhalten für gültige Eingaben. Prüfe den dokumentierten Normalfall und die ausdrücklich abgelehnte Eingabe. Liefere den Diff, die ausgeführten Tests und verbleibende Lücken. Stoppe vor Merge, Deployment oder unerwartetem Zugriff auf externe Daten.

Das Ziel ist die geprüfte Änderung, nicht möglichst lange Aktivität. Für den Wiederanlauf relevante Entscheidungen, offenen Tests und den letzten geprüften Commit im Issue oder PR festhalten, nicht nur im Gespräch. Einen harmlosen Pilotversuch erst nach Freigabe mit Arbeits-, Warte- und Stoppsignal prüfen. Wenn dich speziell ein Rechnerneustart interessiert, separat testen, was danach mit Run, Worktree und offenen Tool-Aufrufen passiert. „Resting“ ist dafür keine Quittung. [Workflow-Checkpoints](workflow-checkpoints.md) · [Aufträge klar formulieren](ki-agenten-klare-auftraege-geben.md)

**Quellenstand:** [Desktop-Verhalten und Goal-Fallback](https://learn.chatgpt.com/docs/long-running-work?surface=app) und [Vorstellung von GPT-6.3 Astra](https://openai.com/index/introducing-gpt-6-3-astra/) am 12.12.2026 geprüft. Die [Responses API](https://developers.openai.com/api/docs/guides/persistent-reasoning) ist eine eigene Oberfläche; API-Limits sind keine Zusage für die App oder ein konkretes Konto. Kein eigener Langlauf, keine Aussage zum verfügbaren Tarif des Lesers.
