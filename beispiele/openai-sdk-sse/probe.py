"""Actual OpenAI Python SDK with a controlled, non-network SSE response."""
import json
from pathlib import Path

import httpx2
from openai import OpenAI

cases = json.loads(Path(__file__).with_name("cases.json").read_text())
expected = Path(__file__).with_name("expected-python.txt").read_text().splitlines()
assert len(expected) == len(cases)
for case, wanted in zip(cases, expected, strict=True):
    seen = []
    def handler(request):
        body = json.loads(request.read())
        assert request.method == "POST"
        assert request.url.host == "127.0.0.1"
        assert request.url.path == "/v1/chat/completions"
        assert body["stream"] is True and body["model"] == "fixture-model"
        assert body["messages"] == [{"role": "user", "content": "fixture"}]
        seen.append(1)
        return httpx2.Response(200, headers={"content-type":"text/event-stream"},
                              content=case["body"].encode("utf-8"))
    text, finishes, count, ended = [], [], 0, "normal"
    with httpx2.Client(transport=httpx2.MockTransport(handler), trust_env=False) as http:
        with OpenAI(api_key="fixture-not-a-credential", base_url="http://127.0.0.1:1/v1",
                    http_client=http, max_retries=0) as client:
            try:
                with client.chat.completions.create(model="fixture-model",
                    messages=[{"role":"user","content":"fixture"}], stream=True) as stream:
                    for part in stream:
                        count += 1
                        for choice in part.choices:
                            if choice.delta.content is not None:
                                text.append(choice.delta.content)
                            if choice.finish_reason is not None:
                                finishes.append(choice.finish_reason)
            except Exception as exc:
                ended = type(exc).__name__
    assert seen == [1], (case["name"], seen)
    line = f'{case["name"]} updates={count} text={"".join(text) or "-"} finish={",".join(finishes) or "-"} end={ended}'
    assert line == wanted, (wanted, line)
    print(line)
