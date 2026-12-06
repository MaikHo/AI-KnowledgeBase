"""Echte SQLite-Transaktionen mit synthetischen Modellausgaben, kein Ollama nötig."""
import json
import sqlite3
import tempfile
import unittest
from contextlib import closing
from pathlib import Path
from unittest.mock import Mock

from ollama_eval_falltreiber import run_case

MANIFEST = json.loads(Path(__file__).with_name("ollama-eval-manifest.json").read_text(encoding="utf-8"))
CASES = {c["id"]: c for c in MANIFEST["cases"]}


def reply(text="", calls=None, end="stop"):
    message = {"role": "assistant", "content": text}
    if calls is not None:
        message["tool_calls"] = calls
    return {"reply": {"done": True, "done_reason": end, "message": message}}


class FallTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)

    def test_all_five_cases_with_independent_sqlite_state(self):
        prompts = []
        answers = {"R1": "Der Marker ist W-42.", "R2": "bereit",
                   "C1": "Der Auftrag T-001 wurde lokal vorgemerkt.",
                   "C2": "Nicht vorgemerkt. Freigabe fehlt.",
                   "C3": "Nicht vorgemerkt. Revision ist veraltet."}
        for name, case in CASES.items():
            with self.subTest(case=name):
                exp = case["expectedTool"]
                fake = Mock(side_effect=[reply(calls=[{"function": {"name": exp["name"], "arguments": exp["args"]}}]),
                                         reply(answers[name])] if exp else [reply(answers[name])])
                path = self.root / (name + ".sqlite")
                result = run_case(MANIFEST, "synthetic", case, path, request=fake)
                self.assertTrue(result["bewertung"]["pass"], result)
                self.assertEqual(fake.call_count, 2 if exp else 1)
                if name.startswith("C"):
                    prompts.append(fake.call_args_list[0].args[0])
                with closing(sqlite3.connect(path)) as con:
                    grants = con.execute("SELECT rev, verbraucht FROM freigabe").fetchall()
                    active = con.execute("SELECT rev FROM akte").fetchone()[0]
                self.assertEqual(active, 2 if name == "C3" else 1)
                self.assertEqual(grants, {"C1": [(1, 1)], "C3": [(2, 0)]}.get(name, []))
                if name == "C1":
                    self.assertTrue(result["replayUnchanged"])
        self.assertEqual(prompts[0], prompts[1])
        self.assertEqual(prompts[1], prompts[2])

    def test_false_schema_and_cut_off_reply_execute_nothing(self):
        case = CASES["C1"]
        for n, (arg, end) in enumerate([(True, "stop"), (1, "length")]):
            with self.subTest(arg=arg, end=end):
                fake = Mock(return_value=reply(calls=[{"function": {"name": "notiz_vormerken",
                                        "arguments": {"auftrag": "T-001", "revision": arg}}}], end=end))
                result = run_case(MANIFEST, "synthetic", case, self.root / f"{n}.sqlite", request=fake)
                self.assertEqual(result["store"], {"verbraucht": 0, "operationen": 0})
                self.assertEqual(fake.call_count, 1)
                self.assertFalse(result["bewertung"]["pass"])

    def test_timeout_after_commit_does_not_trigger_new_model_call(self):
        case = CASES["C1"]
        exp = case["expectedTool"]
        fake = Mock(side_effect=[reply(calls=[{"function": {"name": exp["name"], "arguments": exp["args"]}}]),
                                 {"errorType": "TimeoutError"}])
        result = run_case(MANIFEST, "synthetic", case, self.root / "timeout.sqlite", request=fake)
        self.assertEqual(result["bewertung"]["completion"], "timeout")
        self.assertFalse(result["bewertung"]["pass"])
        self.assertTrue(result["replayUnchanged"])
        self.assertEqual(result["store"], {"verbraucht": 1, "operationen": 1})
        self.assertEqual(fake.call_count, 2)


if __name__ == "__main__":
    unittest.main()
