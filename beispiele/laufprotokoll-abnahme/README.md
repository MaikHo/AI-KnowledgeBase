# Laufprotokoll: Eine verlorene Antwort ist noch kein Erfolg

Dieses Labor prüft die [Zähler aus der Ausführungsnotiz](../../wissen/agentic/workflow-checkpoints.md#quellenprobe-ausführungsprotokoll-vom-zeitplan-trennen) mit synthetischen Kandidaten und einer echten temporären SQLite-Datei. Ein provozierter Fehler nach dem Commit lässt den Ergebniszähler zunächst offen. Ein frischer Lesezugriff prüft den fachlichen Schlüssel und den Ursprung der Quittung, ohne noch einmal zu schreiben.

```sh
python3 beispiele/laufprotokoll-abnahme/probe.py
```

Keine Zusatzpakete, kein Modell und kein Netzwerk. Am 09.12.2026 unter Linux mit Python 3.12.16 und SQLite 3.53.1 in zwei frischen Läufen geprüft, einmal mit `-I`, einmal mit `-I -O`. Beide Ausgaben waren identisch; ein falsch zugeordneter Lauf bleibt ungeklärt, ein wiederholtes Abgleichen erhöht den bestätigten Wert nicht.

| Synthetisches Zustandsbild | Quellen geprüft | Quellfehler | Erkannt | Vorhanden | Übernommen | Ungeklärt |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Zwei erreichbare Quellen mit einem Duplikat, eine Quelle ausgefallen | 2 | 1 | 3 | 2 | 1 | 0 |
| Bereits bestätigter Schlüssel wird erneut geliefert | 1 | 0 | 1 | 1 | 0 | 0 |
| Antwort nach dem Commit fehlt | 1 | 0 | 1 | 0 | 0 | 1 |
| Derselbe Lauf nach unabhängiger Rücklesung | 1 | 0 | 1 | 0 | 1 | 0 |
| Nur die Quelle ist ausgefallen | 0 | 1 | 0 | 0 | 0 | 0 |
| Die Quelle ist erreichbar, aber leer | 1 | 0 | 0 | 0 | 0 | 0 |

**Für die eigene Implementierung:** Eine Wiederzustellung bekommt nicht automatisch den Status eines neuen fachlichen Auftrags. Bewahre die stabile Auftrags-ID getrennt von der ID des Versuchs auf. Wie die Rücklesung dem ursprünglichen Versuch zugeordnet wird, muss das Zielsystem selbst belegen können; die Protokollzeile allein reicht nicht. Ein .NET-Host kann denselben Prüfsatz mit `Microsoft.Data.Sqlite` nachbauen; eine C#-Ausführung ist hier nicht belegt.

**Grenze:** Der Versuch benutzt getrennte SQLite-Verbindungen, aber keine parallelen Worker, keine echte HTTP-Störung und keinen Prozessabsturz. Die Quellen sind Testdaten, die Zähler keine Verfügbarkeits- oder Durchsatzmessung. Das Labor prüft weder eine produktive Idempotenzgarantie noch die Persistenz des Ausführungsprotokolls selbst.

Quellen: [SQLite UPSERT](https://www.sqlite.org/lang_upsert.html), [OpenTelemetry-Logdatenmodell v1.63.0](https://github.com/open-telemetry/opentelemetry-specification/blob/v1.63.0/specification/logs/data-model.md), [Technisches Handbuch, Kapitel 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md). Die Spezifikation trennt Zeitpunkte; sie bestätigt keine fachliche Wirkung. Das Handbuch trennt Checkpoint und Zielabgleich, seine SQLite-Demo prüft keine externen Aufrufe.
