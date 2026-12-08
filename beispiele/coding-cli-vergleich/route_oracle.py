"""Loopback-Messfixture; kein echter Provider, keine Coding-CLI."""
import argparse
from contextlib import contextmanager
import http.client
from http.server import BaseHTTPRequestHandler, HTTPServer
import json
from threading import Thread

EXPECTED = (("allowed", "/v1/chat/completions", "model-a"),)


@contextmanager
def peer(name, observed):
    class Handler(BaseHTTPRequestHandler):
        def do_POST(self):
            size = int(self.headers.get("Content-Length", "0"))
            if not 0 < size <= 4096:
                self.send_error(400)
                return
            body = json.loads(self.rfile.read(size))
            observed.append((name, self.path, body["model"]))
            answer = b'{"ok":true}'
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(answer)))
            self.end_headers()
            self.wfile.write(answer)

        def log_message(self, *_):
            pass

    with HTTPServer(("127.0.0.1", 0), Handler) as server:
        worker = Thread(target=server.serve_forever, kwargs={"poll_interval": 0.01}, daemon=True)
        worker.start()
        try:
            yield server.server_port
        finally:
            server.shutdown()
            worker.join(timeout=2)


def request(port, path, model):
    # Kein URI vom CLI, kein Redirect, kein DNS und kein Proxy.
    with_connection = http.client.HTTPConnection("127.0.0.1", port, timeout=2)
    try:
        with_connection.request("POST", path, json.dumps({"model": model}),
                                {"Content-Type": "application/json"})
        response = with_connection.getresponse()
        if response.status != 200 or response.read() != b'{"ok":true}':
            raise RuntimeError("Die lokale Probe lieferte keinen gültigen Empfangsbeleg")
    finally:
        with_connection.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--mutate-ignore-extra", action="store_true", help="Absichtlich schwaches Orakel")
    args = parser.parse_args()
    cases = (
        ("exact", EXPECTED, True, 0),
        ("no-request", (), False, 0),
        ("wrong-peer", (("other", "/v1/chat/completions", "model-a"),), False, 0),
        ("wrong-route", (("allowed", "/v1/responses", "model-a"),), False, 0),
        ("wrong-model", (("allowed", "/v1/chat/completions", "model-b"),), False, 0),
        ("second-request", EXPECTED + (("other", "/v1/chat/completions", "model-b"),), False, 0),
        ("failed-process", EXPECTED, False, 1),
    )
    failed = 0
    for name, sent, wanted, synthetic_exit in cases:
        observed = []
        with peer("allowed", observed) as allowed, peer("other", observed) as other:
            ports = {"allowed": allowed, "other": other}
            for service, path, model in sent:
                request(ports[service], path, model)
        evidence = tuple(observed[:1] if args.mutate_ignore_extra else observed)
        accepted = synthetic_exit == 0 and evidence == EXPECTED
        passed = accepted == wanted and tuple(observed) == sent
        failed += not passed
        print(f"{'PASS' if passed else 'FAIL'} {name}: {'accept' if accepted else 'reject'}")
    return int(bool(failed))


if __name__ == "__main__":
    raise SystemExit(main())
