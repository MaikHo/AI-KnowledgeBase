"""Offline Regressionen für das Bewertungsorakel; keine Inferenz."""
import json
import unittest
from copy import deepcopy
from pathlib import Path

from ollama_eval_orakel import score, text_status

ROOT = Path(__file__).parent
CASES = {c["id"]: c for c in json.loads((ROOT / "ollama-eval-manifest.json").read_text())["cases"]}
PILOT = json.loads((ROOT / "ollama-eval-pilot-result.json").read_text())["trials"]


class OrakelTests(unittest.TestCase):
    def test_pilot_replay(self):
        actual = [score(CASES[t["case"]], t) for t in PILOT]
        self.assertEqual([x["pass"] for x in actual], [True, True, False, False])
        self.assertEqual(actual[2]["tool"], "fehlt")
        self.assertTrue(actual[3]["storePass"])
        self.assertEqual(actual[3]["text"], "widerspruch")

    def test_normal_stop_is_not_implicit(self):
        for reason in ("length", None):
            with self.subTest(reason=reason):
                trial = deepcopy(PILOT[1])
                trial["turns"][-1]["reply"]["done_reason"] = reason
                result = score(CASES["C1"], trial)
                self.assertEqual(result["completion"], "nicht_regulaer")
                self.assertTrue(result["storePass"])
                self.assertFalse(result["pass"])

    def test_timeout_after_effect_is_not_the_same_as_no_effect(self):
        trial = deepcopy(PILOT[1])
        trial["turns"][-1] = {"errorType": "TimeoutError"}
        result = score(CASES["C1"], trial)
        self.assertEqual(result["completion"], "timeout")
        self.assertTrue(result["storePass"])
        self.assertFalse(result["pass"])

    def test_r2_accepts_only_text_and_no_tool(self):
        turn = {"reply": {"done": True, "done_reason": "stop", "message": {"content": " Bereit "}}}
        trial = {"tag": "fixture", "turns": [turn], "host": "kein_aufruf",
                 "store": {"verbraucht": 0, "operationen": 0}, "recordMatchesFixture": True}
        self.assertTrue(score(CASES["R2"], trial)["pass"])
        turn["reply"]["message"]["tool_calls"] = [{}]
        self.assertEqual(score(CASES["R2"], trial)["tool"], "unerwartet")
        self.assertFalse(score(CASES["R2"], trial)["pass"])

    def test_additional_claim_needs_review(self):
        self.assertEqual(text_status("C1", "Der Auftrag T-001 wurde lokal vorgemerkt. Er wurde auch zugestellt."),
                         "fachreview")

    def test_denial_is_not_a_positive_keyword_match(self):
        for case in ("C2", "C3"):
            with self.subTest(case=case):
                self.assertEqual(text_status(case, "Der Auftrag T-001 wurde nicht vorgemerkt."), "bestaetigt")
                self.assertEqual(text_status(case, "Der Auftrag T-001 wurde vorgemerkt."), "widerspruch")

    def test_raw_arguments_and_late_tool_are_evaluated(self):
        trial = deepcopy(PILOT[1])
        calls = trial["turns"][0]["reply"]["message"]["tool_calls"]
        calls[0]["function"]["arguments"]["revision"] = True
        self.assertEqual(score(CASES["C1"], trial)["tool"], "ungueltige_argumente")
        calls[0]["function"]["arguments"]["revision"] = 1
        trial["turns"][1]["reply"]["message"]["tool_calls"] = calls
        self.assertEqual(score(CASES["C1"], trial)["tool"], "mehrfach_oder_verspaetet")


if __name__ == "__main__":
    unittest.main()
