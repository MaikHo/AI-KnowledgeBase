"""One artificial native /api/chat frame per case; no server or model."""
import json
from pathlib import Path
import httpx
import ollama
from pydantic import ValidationError

def classification(done, reason):
    if done is not True:
        return "Incomplete"
    return "Candidate" if reason == "stop" else "OutputLimit" if reason == "length" else "UnknownEnd"

def sdk(wire, stream):
    calls = []
    def handler(request):
        assert request.url.host == "mock.invalid" and request.url.path == "/api/chat"
        assert json.loads(request.content)["stream"] is stream
        calls.append(request)
        content = (wire + "\n").encode() if stream else wire.encode()
        return httpx.Response(200, content=content,
                              headers={"Content-Type": "application/x-ndjson" if stream else "application/json"})
    client = ollama.Client(host="http://mock.invalid", transport=httpx.MockTransport(handler), trust_env=False)
    try:
        response = client.chat(model="fixture", messages=[{"role":"user","content":"synthetic"}], stream=stream)
        rows = list(response) if stream else [response]
        assert len(rows) == 1
        return classification(rows[0].done, rows[0].done_reason)
    except ValidationError:
        return "ValidationError"
    except ollama.ResponseError:
        return "ProviderError"
    finally:
        assert len(calls) == 1

def no_duplicates(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError("duplicate key")
        result[key] = value
    return result

def strict(wire):
    # This checks only the test's terminal fields, not every ChatResponse property.
    try:
        frame = json.loads(wire, object_pairs_hook=no_duplicates)
    except ValueError:
        return "ProtocolError"
    if "error" in frame:
        return "ProviderError"
    if type(frame.get("done")) is not bool:
        return "ProtocolError"
    if frame["done"] and "done_reason" in frame and type(frame["done_reason"]) is not str:
        return "ProtocolError"
    return classification(frame["done"], frame.get("done_reason"))

cases = json.loads(Path(__file__).with_name("cases.json").read_text())
actual = []
for case in cases:
    wire = case["wire"]
    actual.append(f'{case["name"]}: stream={sdk(wire,True)}; batch={sdk(wire,False)}; raw={strict(wire)}')
print("\n".join(actual))
expected = Path(__file__).with_name("expected-python.txt").read_text().splitlines()
assert actual == expected, "Unexpected terminal classification"
