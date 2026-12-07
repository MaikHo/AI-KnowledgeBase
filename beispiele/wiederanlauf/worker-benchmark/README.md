# SQLite-Queue: Workerzahl und Länge der Schreibtransaktion

Synthetische Messung ohne externe Dienste oder Pakete. Python ≥3.11 und SQLite ≥3.35 (RETURNING); Referenz Linux x86_64, ext4, Python 3.12.16, SQLite 3.53.1. Die Wartezeit simuliert überlappbare Arbeit; sie ist weder Blockierungsorakel noch Tool-Aufruf. Jeder bestätigte Abschluss wird mit einem frischen Readback abgeglichen.

```sh
TMPDIR="$PWD" python3 probe.py
```

[Serie A](ergebnis-1.json), [Serie B](ergebnis-2.json) und [Auswertung](../../../wissen/agentic/workflow-checkpoints.md#praxisprobe-wann-mehr-sqlite-worker-helfen). Zeiten und Lockkonflikte variieren; der verpflichtende Sollzustand sind 96 persistierte Abschlüsse pro Messung mit genau je einem beobachteten Besitzer. Negativkontrolle: beim Finish anstelle von `owner` einen künstlich falschen Besitzer binden; der Versuch muss mit `FINISH-OWNERSHIP` abbrechen.
