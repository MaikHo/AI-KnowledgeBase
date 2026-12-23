"""Synthetic native /api/chat responses, no server or model."""
import json
import unittest
import httpx
import ollama

def frame(content="", done=False, **extra):
    return {"message": {"role": "assistant", "content": content},
            "done": done, **extra}

def consume(frames, stream=True):
    calls = []
    def handler(request):
        assert request.url.host == "mock.invalid"
        assert request.url.path == "/api/chat"
        assert json.loads(request.content)["stream"] == stream
        calls.append(request)
        if stream:
            ndjson = "".join(json.dumps(f) + "\n" for f in frames)
            return httpx.Response(200, content=ndjson.encode(),
                                headers={"Content-Type": "application/x-ndjson"})
        return httpx.Response(200, json=frames[0])
    client = ollama.Client(host="http://mock.invalid",
                           transport=httpx.MockTransport(handler),
                           trust_env=False)
    response = client.chat(model="fixture", messages=[
        {"role": "user", "content": "synthetic input"}], stream=stream)
    result = list(response) if stream else [response]
    assert len(calls) == 1
    return result

def status(responses):
    # Application policy, not the SDK's own status.
    if not responses or responses[-1].done is not True:
        return "Incomplete"
    reason = responses[-1].done_reason
    if reason == "length":
        return "OutputLimit"
    if reason != "stop":
        return "UnknownEnd"
    return "CandidateForValidation"

class TestTerminal(unittest.TestCase):
    def test_explicit_stop_vs_length(self):
        for reason, expected in (("stop", "CandidateForValidation"),
                                 ("length", "OutputLimit")):
            with self.subTest(reason=reason):
                rows = consume([frame("first "), frame("last", True,
                                                        done_reason=reason)])
                self.assertEqual("first last", "".join(r.message.content for r in rows))
                self.assertTrue(rows[-1].done)
                self.assertEqual(rows[-1].done_reason, reason)
                self.assertEqual(status(rows), expected)

    def test_missing_reason_not_a_confirmed_stop(self):
        rows = consume([frame("partial"), frame(done=True)])
        self.assertIsNone(rows[-1].done_reason)
        self.assertEqual(status(rows), "UnknownEnd")

    def test_unknown_reason_preserved(self):
        rows = consume([frame("partial"), frame(done=True, done_reason="future_reason")])
        self.assertEqual(rows[-1].done_reason, "future_reason")
        self.assertEqual(status(rows), "UnknownEnd")

    def test_eof_without_done_returns_normally(self):
        rows = consume([frame("partial")])
        self.assertEqual(len(rows), 1)
        self.assertEqual(status(rows), "Incomplete")

    def test_http_200_error_after_delta(self):
        with self.assertRaises(ollama.ResponseError):
            consume([frame("partial"), {"error": "synthetic error"}])

    def test_non_stream_length_and_missing_reason(self):
        for fields, expected in (({"done_reason": "length"}, "OutputLimit"),
                                 ({}, "UnknownEnd")):
            with self.subTest(fields=fields):
                rows = consume([frame("partial", True, **fields)], stream=False)
                self.assertEqual(status(rows), expected)

if __name__ == "__main__":
    unittest.main(verbosity=2)
