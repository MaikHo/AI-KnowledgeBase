"""Synthetic HTTP loopback comparison; stdlib only."""
from http.client import HTTPConnection
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from threading import Event, Lock, Thread
from concurrent.futures import ThreadPoolExecutor

MARKER = b"data: SYNTHETIC\n\n"
MODES = ("early", "gate", "after-commit", "already-observed")


class Scenario:
    def __init__(self):
        self.lock = Lock()
        self.generation = 0
        self.reached = Event()
        self.resume = Event()

    def read(self):
        with self.lock:
            return self.generation

    def is_current(self, original):
        return self.read() == original

    def revoke(self):
        with self.lock:
            self.generation += 1


def check(ok, mode):
    if not ok:
        raise RuntimeError(mode)


def main():
    cases = {mode: Scenario() for mode in MODES}

    class Handler(BaseHTTPRequestHandler):
        def log_message(self, *_):
            pass

        def frame(self, body):
            self.wfile.write(body)
            self.wfile.flush()

        def response_headers(self):
            self.send_response(200)
            self.send_header("Content-Type", "text/event-stream")
            self.end_headers()

        def do_GET(self):
            mode = self.path.rsplit("/", 1)[-1]
            if mode not in cases:
                self.send_error(404)
                return
            gate = cases[mode]
            original = gate.read()
            if mode == "already-observed":
                self.response_headers()
                self.frame(MARKER)
                check(gate.resume.wait(10), mode)
                if gate.is_current(original):
                    self.frame(b"data: SECOND\n\n")
                return

            allowed = mode != "after-commit" or gate.is_current(original)
            gate.reached.set()
            check(gate.resume.wait(10), mode)
            if mode == "gate":
                allowed = gate.is_current(original)
            self.response_headers()
            self.frame(MARKER if allowed else b"data: REVOKED\n\n")

    with ThreadingHTTPServer(("127.0.0.1", 0), Handler) as server:
        server_thread = Thread(target=server.serve_forever, daemon=True)
        server_thread.start()

        def response(mode):
            conn = HTTPConnection("127.0.0.1", server.server_port, timeout=10)
            try:
                conn.request("GET", "/read/" + mode)
                with conn.getresponse() as res:
                    check(res.status == 200, mode)
                    if mode == "already-observed":
                        check(res.readline() == b"data: SYNTHETIC\n", mode)
                        cases[mode].revoke()
                        cases[mode].resume.set()
                        check(res.read() == b"\n", mode)
                    else:
                        expected = b"data: REVOKED\n\n" if mode == "gate" else MARKER
                        check(res.read() == expected, mode)
            finally:
                conn.close()

        try:
            with ThreadPoolExecutor(max_workers=1) as pool:
                for mode in MODES:
                    pending = pool.submit(response, mode)
                    if mode != "already-observed":
                        gate = cases[mode]
                        check(gate.reached.wait(10), mode)
                        gate.revoke()
                        gate.resume.set()
                    pending.result(timeout=12)
                    print(mode + " PASS")
        finally:
            server.shutdown()
            server_thread.join()


if __name__ == "__main__":
    main()
