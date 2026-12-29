"""Escaped Unicode over a real local SDK STDIO pipe, not an HTTP/model test."""
import json
import os
from pathlib import Path
import select
import subprocess
import sys
import tempfile

META = {
    "io.modelcontextprotocol/protocolVersion": "2026-07-28",
    "io.modelcontextprotocol/clientInfo": {"name": "unicode-fixture", "version": "1"},
    "io.modelcontextprotocol/clientCapabilities": {},
}
CASES = {
    "ascii": r'{"query":"synthetic","limit":10}',
    "escaped-ascii": r'{"query":"\u0073ynthetic","limit":10}',
    "bmp": r'{"query":"\u00e4","limit":10}',
    "pair": r'{"query":"\uD83D\uDE00","limit":10}',
    "lone-high": r'{"query":"\uD800","limit":10}',
    "lone-low": r'{"query":"\uDC00","limit":10}',
    "escaped-control": r'{"query":"\u0000","limit":10}',
    "lone-key": r'{"quer\uD800y":"synthetic","limit":10}',
}

def frame(id_, method, params):
    return json.dumps({"jsonrpc": "2.0", "id": id_, "method": method,
                       "params": {**params, "_meta": META}}, separators=(",", ":"))

def request(id_, tool, arguments):
    return frame(id_, "tools/call", {"name": tool, "arguments": None}).replace(
        '"arguments":null', '"arguments":' + arguments)

def receive(peer, expected_id):
    if not select.select([peer.stdout], [], [], 5)[0]:
        raise TimeoutError("no response")
    line = peer.stdout.readline()
    if not line:
        return None
    reply = json.loads(line.decode("utf-8", errors="strict"))
    assert reply["id"] == expected_id and reply["jsonrpc"] == "2.0"
    return reply

def send(peer, text):
    # JSON escape tokens are intentionally not decoded or normalized by the client.
    peer.stdin.write(text.encode("utf-8", errors="strict") + b"\n")
    peer.stdin.flush()

def verdict(reply):
    if reply is None:
        return {"kind": "eof"}
    if "error" in reply:
        error = reply["error"]
        return {"kind": "rpc-error", "code": error["code"],
                "message": error["message"], "hasData": "data" in error}
    result = reply["result"]
    return {"kind": "tool-error" if result.get("isError") else "tool-ok",
            "text": [entry.get("text") for entry in result["content"]]}

def run_case(dotnet, dll, mode, tool, name, args):
    env = {key: os.environ[key] for key in ("PATH", "DOTNET_ROOT", "DOTNET_CLI_HOME", "XDG_RUNTIME_DIR")
           if key in os.environ}
    with tempfile.TemporaryDirectory() as work:
        with subprocess.Popen([dotnet, str(dll), mode], cwd=work, env=env,
                              stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                              stderr=subprocess.PIPE, bufsize=0) as peer:
            try:
                send(peer, frame(1, "tools/list", {}))
                listing = receive(peer, 1)
                assert {item["name"] for item in listing["result"]["tools"]} == {"schema_only", "host_checked"}
                send(peer, request(2, tool, args))
                outcome = receive(peer, 2)
                follow = None
                if outcome is not None:
                    send(peer, request(3, tool, CASES["ascii"]))
                    follow = verdict(receive(peer, 3))
                peer.stdin.close()
                exit_code = peer.wait(timeout=5)
                diagnostic = peer.stderr.read().decode("utf-8", errors="replace")
                assert not list(Path(work).iterdir())
                return {"mode": mode, "tool": tool, "case": name, "result": verdict(outcome),
                        "follow": follow, "exit": exit_code, "diagnostics": diagnostic.splitlines()}
            finally:
                if peer.poll() is None:
                    peer.kill()
                    peer.wait(timeout=5)

def main():
    dll = Path("bin/Release/net10.0/Probe.dll").resolve()
    rows = [run_case(sys.argv[1], dll, mode, tool, name, args)
            for mode, tool in (("modern", "schema_only"), ("modern", "host_checked"),
                               ("unicode-checked", "host_checked"))
            for name, args in CASES.items()]
    for row in rows:
        strict = row["mode"] == "unicode-checked"
        case = row["case"]
        malformed = case in ("lone-high", "lone-low", "lone-key")
        if malformed:
            expected = {"kind": "rpc-error", "code": -32603, "message": "An error occurred.", "hasData": False}
        elif strict and case == "escaped-control":
            expected = {"kind": "tool-error", "text": ["Erwartet: query (Text) und limit (1–50)."]}
        else:
            expected = {"kind": "tool-ok", "text": ["fixture-ok"]}
        assert row["result"] == expected, row
        assert row["follow"] == {"kind": "tool-ok", "text": ["fixture-ok"]}, row
        assert row["exit"] == 0, row
        # The second invocation is the known-good follow-up. One marker means
        # that the first request never reached the instrumented custom guard.
        expected_markers = 0 if not strict else (1 if malformed else 2)
        assert row["diagnostics"] == ["unicode-guard-entered"] * expected_markers, row
    print(json.dumps(rows, ensure_ascii=True, sort_keys=True, indent=2))

if __name__ == "__main__":
    main()
