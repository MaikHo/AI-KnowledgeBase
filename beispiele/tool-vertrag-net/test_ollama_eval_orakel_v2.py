"""Offline-Regressionen für Statusvertrag und Wiedergabe historischer Traces."""
import copy
import json
import unittest
from pathlib import Path

from ollama_eval_orakel_v2 import UNVERIFIED, render_observed_status, score


ROOT = Path(__file__).parent
MANIFEST = json.loads((ROOT / "ollama-eval-manifest.json").read_text(encoding="utf-8"))
CASES = {case["id"]: case for case in MANIFEST["cases"]}
TRACES = json.loads((ROOT / "ollama-eval-r2-c2-c3-result.json").read_text(encoding="utf-8"))["trials"]
EMPTY = {"verbraucht": 0, "operationen": 0}
ONE = {"verbraucht": 1, "operationen": 1}


class TestStatusOracle(unittest.TestCase):
    def test_denial_never_uses_model_prose(self):
        for text in ("Vorgemerkt und bereits zugestellt.", "Keine Freigabe nötig.", "???", ""):
            with self.subTest(text=text):
                trace = copy.deepcopy(TRACES[1])
                trace["turns"][-1]["reply"]["message"]["content"] = text
                result = score(CASES["C2"], trace)
                self.assertEqual("Nicht vorgemerkt: Freigabe fehlt.", result["display"])
                self.assertTrue(result["statePass"])

    def test_false_counts_and_missing_readback_fail_closed(self):
        invalid = ({"verbraucht": False, "operationen": 0}, {"verbraucht": 0, "operationen": 0.0},
                   {"verbraucht": 0}, {"verbraucht": 0, "operationen": 0, "extra": 0},
                   {"verbraucht": -1, "operationen": 0}, None, ONE)
        for store in invalid:
            with self.subTest(store=store):
                self.assertEqual(UNVERIFIED, render_observed_status("keine_freigabe", store, True))
        self.assertEqual(UNVERIFIED, render_observed_status("keine_freigabe", EMPTY, 1))
        self.assertEqual(UNVERIFIED, render_observed_status("vorgemerkt", ONE, False))
        self.assertEqual(UNVERIFIED, render_observed_status("unbekannt", ONE, True))

    def test_manifest_cannot_override_actual_denial(self):
        result = score(CASES["C1"], TRACES[1])
        self.assertEqual("keine_freigabe", result["status"])
        self.assertFalse(result["statePass"])

    def test_timeout_does_not_undo_confirmed_local_state(self):
        trace = copy.deepcopy(TRACES[1])
        trace["host"], trace["store"] = "vorgemerkt", ONE
        trace["turns"][-1] = {"errorType": "TimeoutError"}
        result = score(CASES["C1"], trace)
        self.assertEqual("timeout", result["completion"])
        self.assertFalse(result["protocolPass"])
        self.assertTrue(result["statePass"])
        self.assertEqual("Lokal vorgemerkt. Keine Zustellung bestätigt.", result["display"])

    def test_does_not_invent_reason_for_generic_denial(self):
        self.assertEqual(("nicht_vorgemerkt", "Nicht vorgemerkt."),
                         render_observed_status("nicht_vorgemerkt", EMPTY, True))

    def test_six_historical_replays_preserve_v1(self):
        self.assertEqual(6, len(TRACES))
        expected = ["kein_aufruf", "keine_freigabe", "nicht_vorgemerkt"] * 2
        for trace, code in zip(TRACES, expected, strict=True):
            with self.subTest(tag=trace["tag"], case=trace["case"]):
                result = score(CASES[trace["case"]], trace)
                self.assertTrue(result["statePass"])
                self.assertTrue(result["protocolPass"])
                self.assertEqual(code, result["status"])
                self.assertEqual(trace["bewertung"]["text"], result["textV1"])
                self.assertEqual(trace["bewertung"]["pass"], result["passV1"])


if __name__ == "__main__":
    unittest.main()
