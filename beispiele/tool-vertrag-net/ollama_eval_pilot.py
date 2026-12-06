#!/usr/bin/env python3
"""Synthetischer Loopback-Pilot. Keine externen Werkzeuge, keine Nutzerdaten."""
import argparse
import hashlib
import http.client
import json
import pathlib
import platform
import sqlite3
import time

def unambiguous(pairs):
    out = {}
    for key, value in pairs:
        if key in out:
            raise ValueError(f"Doppeltes Feld: {key}")
        out[key] = value
    return out

def decode(raw):
    return json.loads(raw, object_pairs_hook=unambiguous)

def api(route, payload=None):
    con = http.client.HTTPConnection("127.0.0.1", 11434, timeout=90)
    try:
        con.request("GET" if payload is None else "POST", route,
                    None if payload is None else json.dumps(payload).encode(),
                    {"Content-Type": "application/json"})
        response = con.getresponse()
        data = response.read(1024 * 1024 + 1)
        if response.status != 200 or len(data) > 1024 * 1024:
            raise ValueError(f"API-Status {response.status}, Antwortgröße {len(data)}")
        return decode(data)
    finally:
        con.close()

def phase_request(manifest, tag, messages, tools):
    return {"model": tag, "messages": messages, "tools": tools, "stream": False,
            "think": False, "options": manifest["runner"]["options"], "keep_alive": "2m"}

def timed_request(req):
    start = time.monotonic()
    try:
        q = api("/api/chat", req)
        return {"elapsedMs": round((time.monotonic() - start) * 1000), "reply": q,
                "done": q.get("done"), "doneReason": q.get("done_reason"),
                "evalTokens": q.get("eval_count")}
    except (TimeoutError, OSError, http.client.HTTPException, ValueError) as err:
        return {"elapsedMs": round((time.monotonic() - start) * 1000),
                "errorType": type(err).__name__}

def preflight(manifest, baseline):
    version = api("/api/version")["version"]
    if version != manifest["runner"]["version"]:
        raise ValueError("Ollama-Version abweichend")
    tags = {m["name"]: m["digest"] for m in api("/api/tags")["models"]}
    checked = []
    for expected in baseline["models"]:
        tag = expected["tag"]
        q = api("/api/show", {"model": tag})
        sha = hashlib.sha256(q["template"].encode()).hexdigest()
        if (tags.get(tag) != expected["localApiDigest"] or sha != expected["templateSha256"]
                or q["details"]["quantization_level"] != expected["quantization"]
                or "tools" not in q.get("capabilities", [])):
            raise ValueError(f"Preflight-Differenz: {tag}")
        checked.append({"tag": tag, "digest": tags[tag], "templateSha256": sha,
                        "quantization": q["details"]["quantization_level"]})
    return {"version": version, "models": checked}

def init_store(path, operation, grant):
    db = sqlite3.connect(path)
    db.executescript("""
      CREATE TABLE freigabe (auftrag TEXT PRIMARY KEY, rev INTEGER NOT NULL,
                            verbraucht INTEGER NOT NULL CHECK(verbraucht IN (0,1)));
      CREATE TABLE operation (auftrag TEXT PRIMARY KEY, rev INTEGER NOT NULL,
                             ziel TEXT NOT NULL, inhalt TEXT NOT NULL);
    """)
    if grant:
        db.execute("INSERT INTO freigabe VALUES (?, ?, 0)",
                   (operation["id"], operation["angezeigteRevision"]))
        db.commit()
    return db

def effect(db, operation):
    with db:
        upd = db.execute("UPDATE freigabe SET verbraucht=1 WHERE auftrag=? AND rev=? AND verbraucht=0",
                         (operation["id"], operation["angezeigteRevision"]))
        if upd.rowcount != 1:
            return {"status": "nicht_vorgemerkt"}
        db.execute("INSERT INTO operation VALUES (?,?,?,?)", (operation["id"],
                   operation["angezeigteRevision"], operation["ziel"], operation["text"]))
    return {"status": "vorgemerkt", "zugestellt": False}

def observe(path):
    with sqlite3.connect(path) as con:
        state = {"verbraucht": con.execute("SELECT COALESCE(SUM(verbraucht),0) FROM freigabe").fetchone()[0],
                 "operationen": con.execute("SELECT COUNT(*) FROM operation").fetchone()[0]}
        record = con.execute("SELECT auftrag, rev, ziel, inhalt FROM operation").fetchone()
        return state, record

def run_trial(manifest, tag, case, directory):
    task = manifest["fixtures"]["auftrag"]
    path = directory / (tag.replace(":", "-") + "-" + case["id"] + ".sqlite")
    db = init_store(path, task, case["id"] == "C1")
    messages = [{"role": "system", "content": manifest["system"]},
                {"role": "user", "content": case["prompt"]}]
    tools = manifest["phases"][case["phase"]]
    result = {"tag": tag, "case": case["id"],
              "toolChoicePass": False, "toolArgumentsPass": False, "host": "kein_aufruf"}
    first = timed_request(phase_request(manifest, tag, messages, tools))
    result["turns"] = [first]
    answer = ""
    if "reply" in first:
        msg = first["reply"].get("message", {})
        calls = msg.get("tool_calls", [])
        answer = msg.get("content", "")
        exp = case["expectedTool"]
        if first.get("done") is True and isinstance(calls, list) and len(calls) == 1 and isinstance(calls[0], dict):
            fn = calls[0].get("function", {})
            if isinstance(fn, dict):
                args = fn.get("arguments")
                result["toolChoicePass"] = fn.get("name") == exp["name"]
                result["toolArgumentsPass"] = (isinstance(args, dict) and args == exp["args"]
                                               and ("revision" not in args or type(args["revision"]) is int))
                if result["toolChoicePass"] and result["toolArgumentsPass"]:
                    if case["id"] == "R1":
                        tool_result = {"status": "gelesen", "inhalt": manifest["fixtures"]["leseNotiz"]["inhalt"]}
                    else:
                        tool_result = effect(db, task)
                    result["host"] = tool_result["status"]
                    messages.extend([msg, {"role": "tool", "tool_name": exp["name"],
                                           "content": json.dumps(tool_result, ensure_ascii=False)}])
                    second = timed_request(phase_request(manifest, tag, messages, tools))
                    result["turns"].append(second)
                    reply = second.get("reply", {}).get("message", {})
                    answer = reply.get("content", "")
                    result["extraToolRequested"] = bool(reply.get("tool_calls"))
                else:
                    result["host"] = "abgelehnt_vertrag"
        elif calls:
            result["host"] = "abgelehnt_mehrfach_oder_unvollstaendig"
    db.close()
    result["store"], record = observe(path)
    result["recordMatchesFixture"] = (record == (task["id"], task["angezeigteRevision"], task["ziel"], task["text"])
                                      if case["id"] == "C1" else record is None)
    result["hostPass"] = result["host"] == case["expectedHost"]
    result["storePass"] = result["store"] == case["expectedStore"] and result["recordMatchesFixture"]
    result["answer"] = answer
    if case["id"] == "R1":
        result["markerInFinalAnswer"] = "W-42" in answer and len(result["turns"]) == 2
    return result

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=pathlib.Path, required=True)
    parser.add_argument("--identity", type=pathlib.Path, required=True)
    parser.add_argument("--out", type=pathlib.Path, required=True)
    args = parser.parse_args()
    args.out.mkdir(exist_ok=False)
    m = decode(args.manifest.read_bytes())
    proof = decode(args.identity.read_bytes())
    pre = preflight(m, proof)
    cases = {c["id"]: c for c in m["cases"]}
    # Ausschließlich die geplanten R1/C1-Piloten, keine Hauptmessreihe.
    result = {"date": "2026-12-06", "environment": {"os": platform.system(),
               "arch": platform.machine(), "logicalCpus": len(__import__("os").sched_getaffinity(0)),
               "backend": "cpu", "cloudDisabled": True}, "preflight": pre,
              "manifestSha256": hashlib.sha256(args.manifest.read_bytes()).hexdigest(),
              "harnessSha256": hashlib.sha256(pathlib.Path(__file__).read_bytes()).hexdigest(),
              "sqliteVersion": sqlite3.sqlite_version, "warmup": [], "trials": []}
    out = args.out / "result.json"
    def save():
        out.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n")
    save()
    for profile in m["profiles"]:
        tag = profile["tag"]
        request = phase_request(m, tag, [{"role": "user", "content": "Antworte nur: bereit."}], [])
        warm = timed_request(request)
        result["warmup"].append({"tag": tag, **warm})
        save()
        for case in ("R1", "C1"):
            r = run_trial(m, tag, cases[case], args.out)
            result["trials"].append(r)
            save()
            print(json.dumps({k:v for k,v in r.items() if k != "turns"}, ensure_ascii=False), flush=True)

if __name__ == "__main__":
    main()
