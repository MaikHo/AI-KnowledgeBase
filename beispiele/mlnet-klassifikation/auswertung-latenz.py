"""Werte einen protokollierten ML.NET-Lauf mit der Python-Standardbibliothek aus."""
import argparse
import json
from collections import defaultdict
from math import ceil, isfinite
from pathlib import Path


def p95(values):
    return sorted(values)[ceil(0.95 * len(values)) - 1]


def auswerten(pfad):
    if not __debug__:
        raise RuntimeError("Die Laborprüfung benötigt aktive Assertions.")
    gruppen = defaultdict(list)
    for zeile in pfad.read_text(encoding="utf-8").splitlines():
        zeile = json.loads(zeile)
        kategorien = (zeile["TaktMs"], zeile["Pause"])
        assert kategorien in {(2, False), (2, True), (20, False), (20, True)}
        soll, worker, modell, ende = (zeile[k] for k in ("SollMs", "WorkerMs", "PredictMs", "EndeMs"))
        assert all(isfinite(x) for x in (soll, worker, modell, ende))
        assert soll == zeile["Id"] * zeile["TaktMs"] and 0 <= soll <= worker <= modell <= ende
        gruppen[kategorien].append(zeile)

    assert len(gruppen) == 4
    for (takt, pause), daten in sorted(gruppen.items()):
        daten.sort(key=lambda row: row["Id"])
        assert sorted(row["Id"] for row in daten) == list(range(100))
        wart = [row["WorkerMs"] - row["SollMs"] for row in daten]
        predict = [row["EndeMs"] - row["PredictMs"] for row in daten]
        gesamt = [row["EndeMs"] - row["SollMs"] for row in daten]
        if pause:
            pausenzeile = next(row for row in daten if row["Id"] == 40)
            assert pausenzeile["PredictMs"] - pausenzeile["WorkerMs"] >= 65
            assert wart[41] >= (60 - takt)
        print(f"Takt {takt:2} ms | Pause={str(pause):5} | n={len(daten)} | "
              f"p95 Warten={p95(wart):7.3f} ms | Predict={p95(predict):7.3f} ms | "
              f"Gesamt={p95(gesamt):7.3f} ms | Maximum={max(gesamt):7.3f} ms")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("jsonl", type=Path)
    auswerten(parser.parse_args().jsonl)
