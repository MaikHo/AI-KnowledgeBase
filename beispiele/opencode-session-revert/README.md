# Session-Revert: Verlauf, lokale Dateien und unabhängige Wirkung

Dieses kleine Host-Modell ist **kein OpenCode-Adapter** und kein Test der tatsächlichen OpenCode-Snapshot-Engine. Es untersucht die aus dem gepinnten OpenCode-2.6.7-Quellcode abgeleiteten Auswahl-/Revert-Regeln, nicht dessen interne Implementierung.

Voraussetzung: Python 3.12 mit Standardbibliothek und SQLite. Vom Repository-Stamm:

```sh
python3 beispiele/opencode-session-revert/probe.py
```

Die Ausgabe muss den neun JSON-Zeilen in `expected.jsonl` entsprechen. Für jede Probe wird ein eigener temporärer Ordner erzeugt und nach Beendigung entfernt. Darin liegen drei ausschließlich künstliche Dateipfade sowie zwei getrennte SQLite-Dateien für Sessionprojektion und unabhängigen Zielspeicher. Ein bereits bestätigter Eintrag `op-1` im Zielspeicher bleibt in allen neun Fällen vorhanden. Kein Modellserver, GitHub-Zugriff, echtes Repository, OpenCode, Netzwerk, Rechtewechsel oder fremder Prozess erforderlich.

Die neun Prüfungen unterscheiden initiales `files:false`, früheste Snapshot-Zuordnung je Pfad, erneutes Dateistaging und Clear, spätere Bearbeitung desselben Pfades, den Wechsel zurück zu Metadaten-Staging, Commit mit und ohne Dateirevert, simulierte Umbenennung und ungültige Grenze. Das Schema ist ein absichtlich vereinfachtes, eigenständiges Lehrmodell; es benutzt echte lokale Schreib- und SQL-Operationen, aber keine Git-Snapshot-Implementierung, kein Event-Replay, keine parallelen Worker, keine Crash-Injektion und keinen tatsächlichen OpenCode-Lauf.

Geprüft mit Python 3.12.16/SQLite 3.55.0 unter Linux. Vergleichsquelle: [OpenCode v2.6.7](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/session/revert.ts). Fachliche Einordnung: [OpenCode-Langlauf](../../wissen/agentic/opencode-autonomer-langlauf.md#opencode-267-session-revert-ist-kein-transaktionsrollback).
