# Subagent-Join und fachliche Abnahme

Kleines **synthetisches Host-Orakel** mit Python 3 (Standardbibliothek, keine externe Abhängigkeit). Es unterscheidet den beobachteten Zustand eines normalen erfolgreich beendeten Agententurns von der fachlichen Annahme eines Auftrags.

```bash
python3 beispiele/opencode-subagent-join/probe.py
```

Neun Fälle prüfen: laufender zugeordneter Job, beendeter aber nicht quittierter Job, ausstehende Nachricht, aktiver Nachfahre, fremder Job, persistente Shell als Ausnahme, quittierter Abbruch, fehlende fachliche Evidenz und tatsächliche Abnahme. Eine quittierte Cancellation darf ein Join-Hindernis beseitigen, aber nicht als Erfolg der benötigten Tests gelten.

Das Modell verwendet vorgegebene Snapshots, keine tatsächlichen Jobs, Threads, OpenCode-Services, Modellrequests oder Neustarts. Es bildet weder sämtliche Sonderwege der Upstream-Implementierung noch die atomaren Datenbank-/Ereignisgrenzen ab. Die Menge `verified` ist eine synthetische Eingabe des eigenen Abnahmeorakels, kein behauptetes Prüfresultat der OpenCode-Runtime. Für tatsächliche Projekte gehören die erwarteten Aufgaben und Nachweise als eigene, persistente Daten in den Host; die Ergebnisliste eines Agents setzt diesen Zustand nicht selbst.

[Quellenprüfung und technische Einordnung](../../wissen/agentic/opencode-autonomer-langlauf.md#opencode-267-subagent-join-ist-keine-fachliche-abnahme).
