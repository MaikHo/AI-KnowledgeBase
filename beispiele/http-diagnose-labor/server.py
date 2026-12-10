"""Synthetische HTTP- und Streaming-Antworten, nur auf IPv4-Loopback."""
import argparse
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
from time import sleep


def encode(value):
    return json.dumps(value, separators=(",", ":"), ensure_ascii=False).encode("utf-8")


class Probe(BaseHTTPRequestHandler):
    def log_message(self, *_):
        # Keine Header, URLs oder Nutzdaten protokollieren.
        pass

    def send_json(self, status, value):
        body = encode(value)
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        if self.path == "/health":
            self.send_json(200, {"status": "ok", "lab": True})
        else:
            self.send_json(404, {"error": "unknown_path"})

    def do_POST(self):
        if self.path not in {"/echo", "/api/chat", "/v1/chat/completions"}:
            self.send_json(404, {"error": "unknown_path"})
            return
        if self.headers.get("Authorization") != "Bearer demo-only":
            self.send_json(401, {"error": "missing_lab_token"})
            return
        if self.headers.get_content_type() != "application/json":
            self.send_json(415, {"error": "expected_json"})
            return
        try:
            n = int(self.headers["Content-Length"])
            if not 0 < n <= 8192:
                raise ValueError()
            request = json.loads(self.rfile.read(n))
            if not isinstance(request, dict):
                raise ValueError()
        except (ValueError, TypeError):
            self.send_json(400, {"error": "bad_lab_body"})
            return
        if self.path == "/echo":
            self.send_json(200, {"accepted": True, "fields": sorted(request)})
            return
        if request.get("stream") is not True:
            self.send_json(400, {"error": "set_stream_true"})
            return
        native = self.path == "/api/chat"
        content_type = "application/x-ndjson" if native else "text/event-stream"
        frames = (
            [encode({"message": {"content": "Hallo"}, "done": False}) + b"\n",
             encode({"message": {"content": ""}, "done": True,
                     "eval_count": 1, "eval_duration": 200000000}) + b"\n"]
            if native else
            [b"data: " + encode({"choices": [{"index": 0, "delta": {"content": "Hallo"}, "finish_reason": None}]}) + b"\n\n",
             b"data: " + encode({"choices": [{"index": 0, "delta": {}, "finish_reason": "stop"}]}) + b"\n\n",
             b"data: " + encode({"choices": [], "usage": {"prompt_tokens": 2, "completion_tokens": 1, "total_tokens": 3}}) + b"\n\n",
             b"data: [DONE]\n\n"]
        )
        self.send_response(200)
        self.send_header("Content-Type", content_type)
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        try:
            for index, frame in enumerate(frames):
                if index:
                    sleep(0.15)  # Absichtliche Laborpause, keine Zeitmessung des Modells.
                self.wfile.write(frame)
                self.wfile.flush()
        except (BrokenPipeError, ConnectionResetError):
            pass


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--port", type=int, default=18779)
    with ThreadingHTTPServer(("127.0.0.1", cli.parse_args().port), Probe) as server:
        print(f"http://127.0.0.1:{server.server_port}", flush=True)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass
