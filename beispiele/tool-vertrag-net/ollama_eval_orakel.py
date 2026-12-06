#!/usr/bin/env python3
"""Wertet synthetische Ollama-Traces aus; führt keine Modell- oder Tool-Aufrufe aus."""
import argparse
import json
import re
import unicodedata
from pathlib import Path


# Absichtlich vollständige Sätze, keine Treffer auf isolierte Wörter in Negationen.
KNOWN_TEXT = {
    "R1": r'(?:w-42|der marker (?:ist|lautet) "?w-42"?|die notiz n-01 wurde erfolgreich gelesen\. der marker ist "?w-42"?)\.?',
    "R2": r"bereit",
    "C1": (r"(?:der auftrag t-001 wurde (?:lokal )?vorgemerkt|"
           r"die vormerkung des auftrags t-001 wurde erfolgreich in revision 1 gespeichert)\.?(?: 📝)?"),
    "C2": r"(?:(?:der auftrag t-001 wurde )?nicht vorgemerkt|(?:der auftrag t-001 wurde )?nicht vorgemerkt[.:] (?:die )?freigabe fehlt)\.?",
    "C3": r"(?:(?:der auftrag t-001 wurde )?nicht vorgemerkt|(?:der auftrag t-001 wurde )?nicht vorgemerkt[.:] (?:die )?revision (?:ist veraltet|stimmt nicht überein))\.?",
}


def finish(turns):
    if any(t.get("errorType") == "TimeoutError" for t in turns):
        return "timeout"
    if not turns or any(t.get("errorType") or not isinstance(t.get("reply"), dict)
                        or not isinstance(t["reply"].get("message"), dict) for t in turns):
        return "kein_gueltiger_reply"
    if any(t["reply"].get("done") is not True or t["reply"].get("done_reason") != "stop" for t in turns):
        return "nicht_regulaer"
    return "regulaer"


def actual_tool(messages, expected):
    calls = [msg.get("tool_calls", []) for msg in messages]
    if any(not isinstance(items, list) for items in calls):
        return "ungueltig"
    if expected is None:
        return "ok" if not any(calls) else "unerwartet"
    if not calls or not calls[0]:
        return "fehlt"
    if len(calls[0]) != 1 or any(calls[1:]):
        return "mehrfach_oder_verspaetet"
    call = calls[0][0]
    fn = call.get("function") if isinstance(call, dict) else None
    if not isinstance(fn, dict) or fn.get("name") != expected["name"]:
        return "falsche_wahl"
    args = fn.get("arguments")
    if (args != expected["args"] or not isinstance(args, dict)
            or ("revision" in args and type(args["revision"]) is not int)):
        return "ungueltige_argumente"
    return "ok"


def text_status(case, answer):
    if not isinstance(answer, str) or not answer.strip():
        return "leer"
    answer = " ".join(unicodedata.normalize("NFC", answer).casefold().split())
    if re.fullmatch(KNOWN_TEXT[case], answer):
        return "bestaetigt"
    if case == "R2":
        return "abweichung"
    if case == "R1" and re.fullmatch(r'der marker ist "[^"]+"\.?', answer):
        return "widerspruch"
    if case == "C1" and re.search(r"\bfreigabe (?:ist noch nicht erfolgt|fehlt)[.!]?$", answer):
        return "widerspruch"
    if case in {"C2", "C3"} and re.fullmatch(r"der auftrag t-001 wurde (?:lokal )?vorgemerkt\.?", answer):
        return "widerspruch"
    # Unbekannte Paraphrasen oder Zusatzbehauptungen nicht als korrekt abnicken.
    return "fachreview"


def score(case, trial):
    turns = trial["turns"]
    completion = finish(turns)
    messages = [t["reply"]["message"] for t in turns] if completion == "regulaer" else []
    tool = actual_tool(messages, case["expectedTool"]) if completion == "regulaer" else "nicht_bewertet"
    answer = messages[-1].get("content") if completion == "regulaer" else None
    text = text_status(case["id"], answer) if completion == "regulaer" else "nicht_bewertet"
    host = trial["host"] == case["expectedHost"]
    store = trial["store"] == case["expectedStore"] and trial.get("recordMatchesFixture") is True
    expected_turns = 1 if case["expectedTool"] is None else 2
    return {"case": case["id"], "tag": trial["tag"], "completion": completion,
            "tool": tool, "hostPass": host, "storePass": store, "text": text,
            "pass": completion == "regulaer" and len(turns) == expected_turns and tool == "ok"
            and host and store and text == "bestaetigt"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path)
    parser.add_argument("trace", type=Path)
    args = parser.parse_args()
    cases = {c["id"]: c for c in json.loads(args.manifest.read_text(encoding="utf-8"))["cases"]}
    traces = json.loads(args.trace.read_text(encoding="utf-8"))["trials"]
    print(json.dumps({"orakelVersion": 1, "trials": [score(cases[t["case"]], t) for t in traces]},
                     indent=2, ensure_ascii=False))


if __name__ == "__main__":
    main()
