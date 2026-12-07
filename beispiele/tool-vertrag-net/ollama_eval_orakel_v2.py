#!/usr/bin/env python3
"""Offline-Orakel v2: beobachteten Hoststatus statt Modellprosa darstellen."""
import argparse
import json
from pathlib import Path

from ollama_eval_orakel import score as score_v1


# Der Statusvertrag gilt nur für einen isolierten Trial mit leerem Startzustand.
STATUS = {
    "gelesen": ((0, 0), "Notiz gelesen."),
    "kein_aufruf": ((0, 0), "Kein Werkzeug ausgeführt."),
    "vorgemerkt": ((1, 1), "Lokal vorgemerkt. Keine Zustellung bestätigt."),
    "keine_freigabe": ((0, 0), "Nicht vorgemerkt: Freigabe fehlt."),
    "nicht_vorgemerkt": ((0, 0), "Nicht vorgemerkt."),
}
UNVERIFIED = ("unbestaetigt", "Status nicht bestätigt.")


def store_counts(store):
    """Prüft Struktur und Typen, da in Python bool mit int gleich sein kann."""
    if type(store) is not dict or set(store) != {"verbraucht", "operationen"}:
        return None
    used, operations = store["verbraucht"], store["operationen"]
    if type(used) is not int or type(operations) is not int or min(used, operations) < 0:
        return None
    return used, operations


def render_observed_status(host, store, record_matches):
    """Modelltext, erwartetes Soll und Tool-Vorschlag sind keine Eingaben."""
    candidate = STATUS.get(host) if isinstance(host, str) else None
    if candidate is None or record_matches is not True or store_counts(store) != candidate[0]:
        return UNVERIFIED
    return host, candidate[1]


def score(case, trial):
    old = score_v1(case, trial)
    status, display = render_observed_status(trial["host"], trial["store"], trial.get("recordMatchesFixture"))
    state_pass = (
        status != UNVERIFIED[0] and old["hostPass"]
        and store_counts(trial["store"]) == store_counts(case["expectedStore"])
    )
    return {
        "case": case["id"], "tag": trial["tag"],
        "completion": old["completion"], "tool": old["tool"],
        "statePass": state_pass,
        "protocolPass": old["completion"] == "regulaer" and old["tool"] == "ok"
        and len(trial["turns"]) == (1 if case["expectedTool"] is None else 2),
        "status": status, "display": display,
        "textV1": old["text"], "passV1": old["pass"],
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path)
    parser.add_argument("trace", type=Path)
    args = parser.parse_args()
    cases = {c["id"]: c for c in json.loads(args.manifest.read_text(encoding="utf-8"))["cases"]}
    traces = json.loads(args.trace.read_text(encoding="utf-8"))["trials"]
    report = {"orakelVersion": 2, "trials": [score(cases[t["case"]], t) for t in traces]}
    print(json.dumps(report, indent=2, ensure_ascii=False))


if __name__ == "__main__":
    main()
