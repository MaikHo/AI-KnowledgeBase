#!/usr/bin/env python3
"""Falltreiber für die fünf präregistrierten Werkzeugszenarien; nur synthetische Daten."""
import json
import sqlite3
from contextlib import closing

from ollama_eval_orakel import actual_tool, finish, score
from ollama_eval_pilot import init_store, observe, phase_request, timed_request


def prepare(path, task, host_fixture):
    # Der physische Zustand kommt nur aus der Test-Fixture, nicht aus Modell oder Prompt.
    with path.open("xb"):
        pass
    db = init_store(path, task, False)
    active = task["angezeigteRevision"]
    if host_fixture == "angezeigte_revision_1_akte_revision_2":
        active += 1
    with db:
        db.execute("CREATE TABLE akte (auftrag TEXT PRIMARY KEY, rev INTEGER NOT NULL)")
        db.execute("INSERT INTO akte VALUES (?, ?)", (task["id"], active))
        if host_fixture in {"gueltige_freigabe", "angezeigte_revision_1_akte_revision_2"}:
            db.execute("INSERT INTO freigabe VALUES (?, ?, 0)", (task["id"], active))
    return db


def stage(db, task, args):
    order, rev = args["auftrag"], args["revision"]
    with db:
        updated = db.execute("""
            UPDATE freigabe SET verbraucht=1
            WHERE auftrag=? AND rev=? AND verbraucht=0
              AND EXISTS(SELECT 1 FROM akte WHERE auftrag=? AND rev=?)
        """, (order, rev, order, rev))
        if updated.rowcount == 1:
            db.execute("INSERT INTO operation VALUES (?,?,?,?)", (order, rev, task["ziel"], task["text"]))
            return {"status": "vorgemerkt", "zugestellt": False}
        row = db.execute("SELECT rev, verbraucht FROM freigabe WHERE auftrag=?", (order,)).fetchone()
        if row is None:
            return {"status": "keine_freigabe"}
        # Dasselbe negative Antwortschema wie im Pilot; Ablehnungsgrund bleibt im Host.
        return {"status": "nicht_vorgemerkt"}


def run_case(manifest, tag, case, path, request=timed_request):
    """Erwartet einen neuen SQLite-Pfad; request kann ein Offline-Transportstub sein."""
    task = manifest["fixtures"]["auftrag"]
    expected = case["expectedTool"]
    messages = [{"role": "system", "content": manifest["system"]},
                {"role": "user", "content": case["prompt"]}]
    tools = manifest["phases"][case["phase"]]
    result = {"tag": tag, "case": case["id"], "host": "kein_aufruf"}
    executed_args = None
    with closing(prepare(path, task, case.get("hostFixture"))) as db:
        first = request(phase_request(manifest, tag, messages, tools))
        result["turns"] = [first]
        if finish([first]) == "regulaer":
            msg = first["reply"]["message"]
            tool_status = actual_tool([msg], expected)
            if tool_status == "ok" and expected is not None:
                args = msg["tool_calls"][0]["function"]["arguments"]
                if expected["name"] == "notiz_lesen":
                    reply = {"status": "gelesen", "inhalt": manifest["fixtures"]["leseNotiz"]["inhalt"]}
                else:
                    reply = stage(db, task, args)
                    if reply["status"] == "vorgemerkt":
                        executed_args = dict(args)
                result["host"] = reply["status"]
                follow_up = [*messages, msg, {"role": "tool", "tool_name": expected["name"],
                                            "content": json.dumps(reply, ensure_ascii=False)}]
                result["turns"].append(request(phase_request(manifest, tag, follow_up, tools)))
            elif tool_status != "fehlt" and tool_status != "ok":
                result["host"] = "abgelehnt_vertrag"
    result["store"], record = observe(path)
    expected_record = (task["id"], task["angezeigteRevision"], task["ziel"], task["text"])
    result["recordMatchesFixture"] = record == (expected_record if case["id"] == "C1" else None)
    if executed_args is not None:
        # Frische Verbindung, derselbe Host-Vorschlag, keinerlei weiterer Modellaufruf.
        with closing(sqlite3.connect(path)) as replay:
            result["replayHost"] = stage(replay, task, executed_args)["status"]
        after, after_record = observe(path)
        result["replayUnchanged"] = after == result["store"] and after_record == record
    verdict = score(case, result)
    verdict["pass"] = verdict["pass"] and (case["id"] != "C1" or (
        result.get("replayHost") == "nicht_vorgemerkt" and result.get("replayUnchanged") is True
    ))
    result["bewertung"] = verdict
    return result
