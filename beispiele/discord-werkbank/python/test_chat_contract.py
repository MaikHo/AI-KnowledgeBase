import json
import unittest
from chat_contract import Caller, ask, answer_text, request_body, utf16_length

ALLOWED = Caller(1, 2, 3)


def reply(**changes):
    return json.dumps({
        "done": True, "done_reason": "stop",
        "message": {"role": "assistant", "content": "Hallo"}, **changes
    }).encode()


class ChatContractTests(unittest.TestCase):
    def test_request_contains_only_chat(self):
        calls = []
        def transport(body):
            calls.append(json.loads(body))
            return reply()
        self.assertEqual(ask(ALLOWED, ALLOWED, "local-model", "Hallo", transport), "Hallo")
        self.assertEqual(set(calls[0]), {"model", "stream", "options", "messages"})
        self.assertEqual(calls[0]["model"], "local-model")
        self.assertFalse(calls[0]["stream"])
        self.assertEqual(calls[0]["messages"][-1], {"role": "user", "content": "Hallo"})
        self.assertEqual(len(calls[0]["messages"]), 2)

    def test_wrong_identity_never_calls_transport(self):
        def forbidden(_):
            self.fail("Transport must not be called")
        for caller in [Caller(None, 2, 3), Caller(4, 2, 3), Caller(1, 4, 3), Caller(1, 2, 4)]:
            with self.subTest(caller=caller), self.assertRaises(PermissionError):
                ask(ALLOWED, caller, "local-model", "Hallo", forbidden)

    def test_invalid_input_never_calls_transport(self):
        for prompt in ["", "  ", "😀" * 501, "a" * 1001]:
            with self.subTest(), self.assertRaises(ValueError):
                ask(ALLOWED, ALLOWED, "local-model", prompt, lambda _: self.fail("Transport called"))
        self.assertTrue(request_body(ALLOWED, ALLOWED, "local-model", "😀" * 500))

    def test_incomplete(self):
        for done in [False, 1, None]:
            with self.subTest(), self.assertRaises(ValueError):
                answer_text(reply(done=done))

    def test_length_not_success(self):
        with self.assertRaises(ValueError):
            answer_text(reply(done_reason="length"))

    def test_bad_message(self):
        for msg in [{}, {"role": "user", "content": "Hallo"}, {"role": "assistant", "content": ""},
                    {"role": "assistant", "content": "Hallo", "tool_calls": [{"function": {}}]}]:
            with self.subTest(), self.assertRaises(ValueError):
                answer_text(reply(message=msg))

    def test_invalid_json_and_buffer(self):
        for body in [b"not-json", b" " * 65537, b"[]", b"\xff"]:
            with self.subTest(), self.assertRaises(ValueError):
                answer_text(body)

    def test_unicode_safe_limit(self):
        result = answer_text(reply(message={"role": "assistant", "content": "a" * 1798 + "😀abc"}))
        self.assertEqual(result, "a" * 1798 + "…")
        self.assertLessEqual(utf16_length(result), 1800)


if __name__ == "__main__":
    unittest.main()
