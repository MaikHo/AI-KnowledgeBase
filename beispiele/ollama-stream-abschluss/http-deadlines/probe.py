import asyncio
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import subprocess, threading, time
import httpx

class Fixture(BaseHTTPRequestHandler):
    def log_message(self, *_): pass
    def do_GET(self):
        chunks = {"short":[(0,b"text\ndone\n")],
                  "silent":[(.85,b"text\ndone\n")],
                  "drip":[(0,b"text\n")]+[(.10,b"noise\n")]*8+[(0,b"done\n")]}[self.path[1:]]
        self.send_response(200)
        self.send_header("Content-Length", str(sum(len(c) for _,c in chunks)))
        self.end_headers(); self.wfile.flush()
        try:
            for delay, chunk in chunks:
                if delay: time.sleep(delay)
                self.wfile.write(chunk); self.wfile.flush()
        except (BrokenPipeError, ConnectionResetError): pass

async def py(url, use_budget):
    async with httpx.AsyncClient(trust_env=False, timeout=httpx.Timeout(0.30)) as client:
        async def read():
            async with client.stream("GET", url) as response:
                response.raise_for_status()
                seen = False
                async for line in response.aiter_lines():
                    if line == "text": seen = True
                    if line == "done" and seen: return "complete"
            return "no-terminal"
        try:
            if use_budget:
                async with asyncio.timeout(.55): return await read()
            return await read()
        except httpx.ReadTimeout: return "read-timeout"
        except TimeoutError: return "request-deadline"

expected = {
  "short": ("complete","complete","complete","complete"),
  "silent": ("complete","request-deadline","read-timeout","read-timeout"),
  "drip": ("complete","request-deadline","complete","request-deadline"),
}
with ThreadingHTTPServer(("127.0.0.1",0),Fixture) as server:
    threading.Thread(target=server.serve_forever,daemon=True).start()
    try:
        cases = 0
        for path, target in expected.items():
            url=f"http://127.0.0.1:{server.server_port}/{path}"
            a,b=(subprocess.check_output(["dotnet","bin/Release/net10.0/Probe.dll",url,m],text=True,timeout=5).strip() for m in ("headers","budget"))
            c,d=(asyncio.run(py(url,m)) for m in (False,True))
            got=(a,b,c,d)
            print(path, *got)
            assert got==target, (path,got,target)
            cases+=len(got)
        print(f"{cases}/{cases}")
    finally:
        server.shutdown()
