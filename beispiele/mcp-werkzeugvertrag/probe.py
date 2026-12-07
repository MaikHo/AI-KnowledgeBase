"""Auf echter STDIO-Pipe prüfen, ohne dass der Client das Tool-Schema validiert."""
import json
import os
from pathlib import Path
import select
import subprocess
import sys
import tempfile

def require(condition, label):
    if not condition:
        raise RuntimeError(label)

def run():
    dll = Path("bin/Release/net10.0/Probe.dll").resolve()
    env = {key: os.environ[key] for key in ("PATH", "DOTNET_ROOT", "DOTNET_CLI_HOME", "XDG_RUNTIME_DIR")
           if key in os.environ}
    metadata = {
        "io.modelcontextprotocol/protocolVersion": "2026-07-28",
        "io.modelcontextprotocol/clientInfo": {"name": "contract-fixture", "version": "1"},
        "io.modelcontextprotocol/clientCapabilities": {},
    }
    with tempfile.TemporaryDirectory() as work:
        with subprocess.Popen([sys.argv[1], str(dll)], stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                              stderr=subprocess.PIPE, encoding="utf-8", cwd=work, env=env) as child:
            seq = 0

            def request(method, params, include_meta=True):
                nonlocal seq
                seq += 1
                if include_meta:
                    params = {**params, "_meta": metadata}
                child.stdin.write(json.dumps({"jsonrpc": "2.0", "id": seq, "method": method,
                                              "params": params}) + "\n")
                child.stdin.flush()
                require(select.select([child.stdout], [], [], 4)[0], "no reply")
                result = json.loads(child.stdout.readline())
                require(result.get("id") == seq and result.get("jsonrpc") == "2.0", "wrong reply")
                return result

            try:
                listed = request("tools/list", {})["result"]["tools"]
                schemas = {row["name"]: row["inputSchema"] for row in listed}
                require(set(schemas) == {"schema_only", "host_checked"}, "tool list changed")
                require(schemas["schema_only"] == schemas["host_checked"], "schemas not equal")
                require(schemas["schema_only"]["additionalProperties"] is False, "schema not closed")

                base = {"query": "synthetic", "limit": 10}
                probes = [("normal", base), ("extra", {**base, "hint": "synthetic-only"}),
                          ("limit", {**base, "limit": 51}), ("missing", {"query": "synthetic"})]
                rows = []
                for fixture in ("schema_only", "host_checked"):
                    for case, arguments in probes:
                        reply = request("tools/call", {"name": fixture, "arguments": arguments})
                        tool_result = reply.get("result")
                        if tool_result is None:
                            rows.append({"tool": fixture, "case": case,
                                         "classification": "protocol",
                                         "code": reply["error"]["code"]})
                        else:
                            error = tool_result.get("isError") is True
                            text = tool_result["content"][0]["text"]
                            require("synthetic-only" not in text, "unexpected raw argument")
                            rows.append({"tool": fixture, "case": case,
                                         "classification": "tool_error" if error else "tool_ok",
                                         "payload": text})
                require(rows[0]["payload"] == "fixture-ok" and rows[4]["payload"] == "fixture-ok",
                        "valid calls must succeed in both")
                require(rows[1]["classification"] == "tool_ok" and rows[1]["payload"] == "fixture-ok",
                        "schema-only arm changed its unknown-key handling")
                require(rows[2]["classification"] == "tool_ok" and "error" in rows[2]["payload"],
                        "schema-only arm changed its error-text handling")
                require(all(r["classification"] == "tool_error" for r in rows[5:]),
                        "the host did not report all invalid calls as tool errors")
                no_version = request("tools/list", {}, include_meta=False)
                require(no_version["error"]["code"] == -32602, "no revision unexpectedly accepted")
                require(not list(Path(work).iterdir()), "unexpected fixture workspace mutation")
                print(json.dumps({"missingRevisionError": no_version["error"]["code"], "cases": rows},
                                 ensure_ascii=False, sort_keys=True, indent=2))
                child.stdin.close()
                require(child.wait(timeout=5) == 0, "EOF was not clean")
                require(not child.stderr.read(), "nonempty diagnostic stream")
            finally:
                if child.poll() is None:
                    child.kill()
                    child.wait(timeout=5)

run()
