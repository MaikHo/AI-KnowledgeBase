"""Defensive synthetic replay/visibility probe. Loopback only."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager, ExitStack
from http.client import HTTPConnection
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import os
from pathlib import Path
import subprocess
import sys
from threading import Event, Lock, Thread
from urllib.parse import parse_qs, urlencode, urlsplit

MARKER = b"data: SYNTHETIC\n\n"
STOP = b"data: REVOKED\n\n"


def require(condition, label):
    if not condition:
        raise RuntimeError(label)


def get(port, path):
    conn = HTTPConnection("127.0.0.1", port, timeout=10)
    try:
        conn.request("GET", path)
        with conn.getresponse() as result:
            return result.status, result.read()
    finally:
        conn.close()


class QuietHandler(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def send(self, body):
        self.send_response(200)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)


class Policy:
    def __init__(self):
        self.revision = 1
        self.allowed = True
        self.lock = Lock()

    def move(self, allowed):
        with self.lock:
            self.revision += 1
            self.allowed = allowed
            return self.revision

    def read(self):
        with self.lock:
            return self.revision if self.allowed else -1


def current(port):
    status, body = get(port, "/generation")
    require(status == 200, "policy read")
    return int(body)


def serve_gateway(policy_port):
    remembered = current(policy_port)

    class Gateway(QuietHandler):
        def do_GET(self):
            q = parse_qs(urlsplit(self.path).query)
            revision = int(q["rev"][0])
            visible = remembered if q.get("mode") == ["cache"] else current(policy_port)
            self.send(MARKER if revision == visible else STOP)

    with ThreadingHTTPServer(("127.0.0.1", 0), Gateway) as server:
        print(server.server_port, flush=True)
        server.serve_forever()


@contextmanager
def serve(handler):
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server:
        thread = Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            yield server.server_port
        finally:
            server.shutdown()
            thread.join()


@contextmanager
def gateway_process(mode, policy_port, dll):
    if mode == "python":
        cmd = [sys.executable, __file__, "--gateway", str(policy_port)]
    else:
        cmd = ["dotnet", str(dll), str(policy_port)]
    proc = subprocess.Popen(cmd, stdout=subprocess.PIPE, text=True)
    try:
        from selectors import DefaultSelector, EVENT_READ
        with DefaultSelector() as selector:
            selector.register(proc.stdout, EVENT_READ)
            require(selector.select(10), "gateway startup deadline")
            yield int(proc.stdout.readline().strip()), proc.pid
    finally:
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except subprocess.TimeoutExpired:
            proc.kill()
            proc.wait()
        proc.stdout.close()


def run(mode, dll):
    policy = Policy()
    staged, release = Event(), Event()

    class Authority(QuietHandler):
        def do_GET(self):
            self.send(str(policy.read()).encode("ascii"))

    with ExitStack() as stack:
        policy_port = stack.enter_context(serve(Authority))
        a, pa = stack.enter_context(gateway_process(mode, policy_port, dll))
        b, pb = stack.enter_context(gateway_process(mode, policy_port, dll))
        require(len({os.getpid(), pa, pb}) == 3 and a != b, "two distinct gateways")

        class Proxy(QuietHandler):
            def do_GET(self):
                q = parse_qs(urlsplit(self.path).query)
                target = {"a": a, "b": b}[q["node"][0]]
                payload = urlencode({"rev": q["rev"][0], "mode": q["mode"][0]})
                status, body = get(target, "/frame?" + payload)
                require(status == 200, "upstream response")
                if q.get("buffer") == ["yes"]:
                    staged.set()
                    require(release.wait(10), "proxy buffer deadline")
                self.send(body)

        proxy_port = stack.enter_context(serve(Proxy))

        def fetch(node, rev, fresh="fresh", buffer="no"):
            q = urlencode({"node": node, "rev": rev, "mode": fresh, "buffer": buffer})
            status, body = get(proxy_port, "/frame?" + q)
            require(status == 200, "proxy response")
            return body

        require(fetch("a", 1) == MARKER, "positive A")
        print("positive-through-a PASS")
        policy.move(False)
        require(fetch("b", 1, "cache") == MARKER, "stale B negative control")
        print("stale-b-counterexample PASS")
        require(fetch("b", 1) == STOP, "fresh B after revoke")
        print("fresh-b-revoked PASS")
        grant = policy.move(True)
        require(fetch("b", 1) == STOP and fetch("b", grant) == MARKER, "old replay")
        print("old-cursor-after-regrant PASS")

        with ThreadPoolExecutor(max_workers=1) as pool:
            held = pool.submit(fetch, "a", grant, "fresh", "yes")
            try:
                require(staged.wait(10), "upstream bytes reached proxy")
                policy.move(False)
                require(fetch("b", grant) == STOP, "new B frame denied")
                print("new-frame-blocked-at-b PASS")
            finally:
                release.set()
            require(held.result(timeout=10) == MARKER, "old buffered body visible")
            print("proxy-buffer-already-handed-off PASS")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--gateway", type=int)
    parser.add_argument("--mode", choices=("python", "csharp"), default="python")
    parser.add_argument("--dll", type=Path)
    args = parser.parse_args()
    if args.gateway:
        serve_gateway(args.gateway)
    else:
        require(args.mode != "csharp" or (args.dll and args.dll.is_file()), "existing --dll")
        run(args.mode, args.dll.resolve() if args.dll else None)
