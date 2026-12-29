"""Read-only HTTP admission matrix against a local Basalt v0.12.0 CPU mock.
No actual model, external network, credentials or production server.
Run from the pinned public Basalt checkout with its locked Python environment.
"""
import contextlib
import http.client
import json
import sys

from serve.handler import serve
from serve.tests.test_serve_split import _free_port, _service

KEY = "synthetic-fixture-key"


def request(port, path, *, key=None, method="GET", origin=None):
    """Fixed loopback socket; no redirect, external hostname or body."""
    headers = {}
    if key is not None:
        headers["Authorization"] = "Bearer " + key
    if origin is not None:
        headers["Origin"] = origin
        headers["Access-Control-Request-Method"] = "POST"
        headers["Access-Control-Request-Headers"] = "authorization, content-type"
    client = http.client.HTTPConnection("127.0.0.1", port, timeout=10)
    try:
        client.request(method, path, headers=headers)
        response = client.getresponse()
        response.read()
        return response.status, response.getheader("Access-Control-Allow-Origin")
    finally:
        client.close()


def main():
    api, web = _free_port(), _free_port()
    while web == api:
        web = _free_port()
    # Suppress incidental engine output; emit only deterministic status observations.
    with contextlib.redirect_stdout(sys.stderr):
        server = serve(_service(KEY), host="127.0.0.1", port=api,
                       web_host="127.0.0.1", web_port=web)
        try:
            expected = {
                "/": ((404, 404), (200, 200)),
                "/health": ((200, 200), (200, 200)),
                "/openapi.json": ((200, 200), (200, 200)),
                "/v1/models": ((401, 200), (404, 404)),
                "/metrics": ((401, 200), (404, 404)),
                "/status": ((404, 404), (401, 200)),
                "/api/monitor": ((404, 404), (401, 200)),
            }
            rows = []
            for path, want in expected.items():
                actual = tuple(tuple(request(port, path, key=key)[0]
                                     for key in (None, KEY)) for port in (api, web))
                assert actual == want, (path, actual, want)
                rows.append(dict(path=path, api=list(actual[0]), web=list(actual[1])))
            own = f"http://127.0.0.1:{web}"
            foreign = "https://unrelated.invalid"
            preflight_own = request(api, "/v1/chat/completions", method="OPTIONS", origin=own)
            preflight_foreign = request(api, "/v1/chat/completions", method="OPTIONS", origin=foreign)
            assert preflight_own == (204, own)
            assert preflight_foreign == (204, None)
            preflight = {"own_page": [204, True], "unlisted_origin": [204, False]}
        finally:
            server.shutdown()
            server.server_close()
    print(json.dumps({"credential_order": ["none", "fixture_key"], "routes": rows,
                      "preflight_status_and_cors_allowed": preflight,
                      "http_assertions": 30, "model_run": False}, indent=2))


if __name__ == "__main__":
    main()
