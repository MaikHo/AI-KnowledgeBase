"""Actual SDK, controlled HTTP transport. No credentials, sockets, model or tool."""
import json
import httpx2
from openai import OpenAI, APIStatusError

SUCCESS = {
    "id": "chatcmpl-fixture", "object": "chat.completion", "created": 1,
    "model": "fixture-model", "choices": [{"index": 0, "finish_reason": "stop",
    "message": {"role": "assistant", "content": "fixture result"}}],
}

CASES = [
    ("503-then-ok", 503, None, False, False),
    ("409-then-ok", 409, None, False, False),
    ("429-veto", 429, "false", False, False),
    ("400-override", 400, "true", False, False),
    ("503-disabled", 503, None, True, False),
    ("503-exhausted", 503, None, False, True),
]

def probe(case):
    name, status, override, disabled, permanent = case
    seen = []
    def handler(request):
        body = json.loads(request.read())
        assert request.method == "POST"
        assert request.url.host == "127.0.0.1"
        assert request.url.path == "/v1/chat/completions"
        assert body["model"] == "fixture-model"
        assert body["messages"] == [{"role": "user", "content": "fixture"}]
        seen.append((request.content, request.headers.get("Idempotency-Key")))
        if len(seen) == 1 or permanent:
            headers = {"retry-after-ms": "1"}
            if override is not None:
                headers["x-should-retry"] = override
            return httpx2.Response(status, headers=headers,
                json={"error": {"message": "synthetic error", "type": "fixture"}})
        return httpx2.Response(200, json=SUCCESS)
    with httpx2.Client(transport=httpx2.MockTransport(handler), trust_env=False) as http:
        opts = {"max_retries": 0} if disabled else {}
        with OpenAI(api_key="fixture-not-a-credential", base_url="http://127.0.0.1:1/v1",
                    http_client=http, **opts) as client:
            try:
                reply = client.chat.completions.create(model="fixture-model",
                    messages=[{"role": "user", "content": "fixture"}])
                assert reply.choices[0].message.content == "fixture result"
                outcome = 200
            except APIStatusError as exc:
                outcome = exc.status_code
    assert len({b for b, _ in seen}) == 1
    assert all(key is None for _, key in seen)
    print(name, len(seen), outcome, "key=absent")
    return len(seen), outcome

EXPECTED = [(2, 200), (2, 200), (1, 429), (2, 200), (1, 503), (3, 503)]
for row, expected in zip(CASES, EXPECTED, strict=True):
    assert probe(row) == expected
