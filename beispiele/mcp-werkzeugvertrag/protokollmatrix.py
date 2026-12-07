"""Eine unveränderte Tool-Implementierung, zwei MCP-Generationen über frische STDIO-Prozesse."""
import json
import os
from pathlib import Path
import select
import subprocess
import sys
import tempfile

MODERN = "2026-07-28"
LEGACY = "2025-11-25"
DOTTED = "io.modelcontextprotocol/"
CLIENT = {"name": "protocol-matrix", "version": "1"}
META = {DOTTED + "protocolVersion": MODERN, DOTTED + "clientInfo": CLIENT,
        DOTTED + "clientCapabilities": {}}
ARGS = {"query": "synthetic", "limit": 1}

def require(condition, label):
    if not condition:
        raise RuntimeError(label)

def run_case(dotnet, dll, mode, generation):
    env = {key: os.environ[key] for key in ("PATH", "DOTNET_ROOT", "DOTNET_CLI_HOME", "XDG_RUNTIME_DIR")
           if key in os.environ}
    with tempfile.TemporaryDirectory() as work:
        with subprocess.Popen([dotnet, str(dll), mode], stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                              stderr=subprocess.PIPE, encoding="utf-8", cwd=work, env=env) as peer:
            seq = 0

            def send(method, params=None, notify=False):
                nonlocal seq
                payload = {"jsonrpc": "2.0", "method": method}
                if params is not None:
                    payload["params"] = params
                if not notify:
                    seq += 1
                    payload["id"] = seq
                peer.stdin.write(json.dumps(payload) + "\n")
                peer.stdin.flush()
                if notify:
                    return None
                require(select.select([peer.stdout], [], [], 5)[0], "no reply")
                reply = json.loads(peer.stdout.readline())
                require(reply.get("jsonrpc") == "2.0" and reply.get("id") == seq, "wrong reply")
                return reply

            def call(method, params):
                return send(method, {**params, "_meta": META} if generation == MODERN else params)

            try:
                entry = "initialize" if generation == LEGACY else "tools/list"
                if entry == "initialize":
                    hello = send(entry, {"protocolVersion": LEGACY, "capabilities": {}, "clientInfo": CLIENT})
                else:
                    hello = call(entry, {})
                row = {"server": mode, "clientRevision": generation, "firstRequest": entry}
                if "error" in hello:
                    row.update(outcome="protocol_error", code=hello["error"]["code"])
                    payload = None
                else:
                    row["outcome"] = "tool_ok"
                    if entry == "initialize":
                        row["negotiated"] = hello["result"]["protocolVersion"]
                        require(row["negotiated"] == LEGACY, "different legacy revision")
                        send("notifications/initialized", notify=True)
                        listing = call("tools/list", {})
                    else:
                        listing = hello
                    schema = next(x["inputSchema"] for x in listing["result"]["tools"]
                                  if x["name"] == "host_checked")
                    good = call("tools/call", {"name": "host_checked", "arguments": ARGS})["result"]
                    bad = call("tools/call", {"name": "host_checked", "arguments": {**ARGS, "extra": True}})["result"]
                    require(good.get("isError") is not True and good["content"][0]["text"] == "fixture-ok",
                            "valid tool call did not succeed")
                    require(bad.get("isError") is True, "host validation did not reject extra argument")
                    row.update(tool="host_checked", invalidArgumentRejected=True)
                    payload = schema
                require(not list(Path(work).iterdir()), "unexpected fixture workspace mutation")
                peer.stdin.close()
                require(peer.wait(timeout=5) == 0, "EOF was not clean")
                require(not peer.stderr.read(), "nonempty diagnostic stream")
                return row, payload
            finally:
                if peer.poll() is None:
                    peer.kill()
                    peer.wait(timeout=5)

def main():
    dll = Path("bin/Release/net10.0/Probe.dll").resolve()
    found = [run_case(sys.argv[1], dll, mode, revision)
             for mode in ("modern", "legacy", "dual") for revision in (MODERN, LEGACY)]
    expected = ["tool_ok", "protocol_error", "protocol_error", "tool_ok", "tool_ok", "tool_ok"]
    for (row, _), verdict in zip(found, expected, strict=True):
        require(row["outcome"] == verdict, f"server={row['server']} revision={row['clientRevision']}: "
                f"expected {verdict}, observed {row['outcome']}")
        if verdict == "protocol_error":
            require(row["code"] == -32022, "wrong protocol error code")
    schemas = [schema for _, schema in found if schema is not None]
    require(len(schemas) == 4 and all(schema == schemas[0] for schema in schemas), "schema differed between eras")
    print(json.dumps({"sameInputSchema": True, "cases": [row for row, _ in found]},
                     ensure_ascii=False, sort_keys=True, indent=2))

if __name__ == "__main__":
    main()
