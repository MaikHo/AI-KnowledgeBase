"""Probe the real OpenCode CLI and an isolated local server, not a model."""
import base64
import copy
import json
import os
from pathlib import Path
import socket
import subprocess
import sys
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

BINARY = Path(sys.argv[1]).resolve()
PASSWORD = "synthetic-loopback-probe"
AUTH = "Basic " + base64.b64encode(("opencode:" + PASSWORD).encode()).decode()


def probe(root):
    # No inherited provider credentials, user config, or working directory.
    for name in ("config", "data", "cache", "state", "run", "tmp", "work"):
        (root / name).mkdir()
    env = {
        "PATH": os.defpath, "HOME": str(root), "NO_COLOR": "1",
        "XDG_CONFIG_HOME": str(root / "config"),
        "XDG_DATA_HOME": str(root / "data"),
        "XDG_CACHE_HOME": str(root / "cache"),
        "XDG_STATE_HOME": str(root / "state"),
        "XDG_RUNTIME_DIR": str(root / "run"), "TMPDIR": str(root / "tmp"),
        "OPENCODE_DISABLE_AUTOUPDATE": "1",
        "OPENCODE_DISABLE_TELEMETRY": "1",
        "OPENCODE_DISABLE_MODELS_FETCH": "1",
        "OPENCODE_PASSWORD": PASSWORD,
    }
    # The port is selected for this run; the server listens only on loopback.
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    url = f"http://127.0.0.1:{port}"

    def request(path, body=None):
        data = None if body is None else json.dumps(body).encode()
        req = Request(url + path, data=data, headers={
            "Authorization": AUTH, "Content-Type": "application/json",
        })
        try:
            with urlopen(req, timeout=5) as response:
                return response.status, json.load(response)
        except HTTPError as exc:
            return exc.code, json.load(exc)

    def cli(*args):
        return subprocess.run([str(BINARY), *args, "--server", url],
            cwd=root / "work", env=env, stdin=subprocess.DEVNULL,
            capture_output=True, text=True, timeout=30, check=False)

    def get_session(session_id):
        return request("/api/session/" + session_id)[0]

    def get_messages(session_id):
        status, response = request("/api/session/" + session_id + "/message?order=asc")
        assert status == 200
        return response["data"]

    def import_cli(data):
        file = root / "payload.json"
        file.write_text(json.dumps(data), encoding="utf-8")
        result = cli("session", "import", str(file))
        return {"exit": result.returncode, "stdout": result.stdout.strip(),
                "stderr": result.stderr.strip()}

    with (root / "server.log").open("w") as log:
        proc = subprocess.Popen([str(BINARY), "serve", "--hostname", "127.0.0.1",
                                 "--port", str(port)], cwd=root / "work",
                                env=env, stdout=log, stderr=log)
        try:
            for _ in range(100):
                if proc.poll() is not None:
                    raise RuntimeError("Private server ended before readiness")
                try:
                    if request("/api/location")[0] == 200:
                        break
                except (URLError, OSError):
                    pass
                time.sleep(0.1)
            else:
                raise RuntimeError("Private server did not become ready")
            status, template = request("/api/session", {"title": "Synthetic template"})
            assert status == 200
            source = {"info": {**template["data"], "id": "ses_probe_source", "title": "Source"},
                      "messages": [{"id": "msg_probe_shared", "type": "user",
                                    "text": "synthetic", "time": {"created": 1}}]}
            output = []
            result = import_cli(source)
            assert result == {"exit": 0, "stdout": "Imported session: ses_probe_source", "stderr": ""}
            assert get_session("ses_probe_source") == 200
            assert [m["id"] for m in get_messages("ses_probe_source")] == ["msg_probe_shared"]
            output.append({"case": "initial", **result, "readback": 200, "messages": 1})

            # Export through the actual CLI, then change only the session identity.
            export = cli("session", "export", "ses_probe_source")
            assert export.returncode == 0 and not export.stderr.strip()
            exported = json.loads(export.stdout)
            assert exported["info"]["id"] == "ses_probe_source"
            assert [m["id"] for m in exported["messages"]] == ["msg_probe_shared"]
            original_messages = get_messages("ses_probe_source")
            original_info = request("/api/session/ses_probe_source")[1]["data"]
            assert original_messages[0]["text"] == "synthetic" and original_info["title"] == "Source"

            for name, session_id, message_ids, expected_readback, conflict_text in (
                ("same_session", "ses_probe_source", ["msg_probe_shared"], 200, "Session already exists"),
                ("new_session_old_message", "ses_probe_clone", ["msg_probe_shared"], 404, "Session messages already exist"),
                ("duplicate_within_payload", "ses_probe_duplicate", ["msg_probe_dup", "msg_probe_dup"], 404, "Session messages already exist"),
            ):
                candidate = copy.deepcopy(exported)
                candidate["info"]["id"] = session_id
                base = candidate["messages"][0]
                candidate["messages"] = [{**base, "id": mid} for mid in message_ids]
                if name == "same_session":
                    candidate["info"]["title"] = "Different title"
                    candidate["messages"][0]["text"] = "different content"
                result = import_cli(candidate)
                assert result == {"exit": 0, "stdout": "", "stderr": "Session already exists"}
                status, error = request("/api/experimental/session/import", candidate)
                assert status == 409 and error["resource"] == session_id
                assert error["message"] == conflict_text + ": " + session_id
                assert get_session(session_id) == expected_readback
                assert get_messages("ses_probe_source") == original_messages
                assert request("/api/session/ses_probe_source")[1]["data"]["title"] == original_info["title"]
                output.append({"case": name, **result, "api": status, "api_message": error["message"],
                               "readback": expected_readback, "source_unchanged": True})

            # Fresh independent identities provide a positive control.
            candidate = copy.deepcopy(exported)
            candidate["info"]["id"] = "ses_probe_fresh"
            candidate["messages"][0]["id"] = "msg_probe_fresh"
            result = import_cli(candidate)
            assert result == {"exit": 0, "stdout": "Imported session: ses_probe_fresh", "stderr": ""}
            assert get_session("ses_probe_fresh") == 200
            assert [m["id"] for m in get_messages("ses_probe_fresh")] == ["msg_probe_fresh"]
            assert get_messages("ses_probe_source") == original_messages
            output.append({"case": "fresh_ids", **result, "readback": 200, "messages": 1})
            return output
        finally:
            proc.terminate()
            try:
                proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()


if __name__ == "__main__":
    # A new empty temporary directory per run. It is removed only after the
    # owned server exits. Use the optional second argument for its parent.
    parent = Path(sys.argv[2]).resolve() if len(sys.argv) > 2 else None
    with tempfile.TemporaryDirectory(prefix="opencode-import-probe-", dir=parent) as tmp:
        print(json.dumps(probe(Path(tmp)), ensure_ascii=False, indent=2))
