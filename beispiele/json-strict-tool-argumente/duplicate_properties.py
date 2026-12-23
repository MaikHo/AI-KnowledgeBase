import json
import unittest

class DuplicatePropertyError(ValueError):
    pass

def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise DuplicatePropertyError("duplicate JSON property")
        result[key] = value
    return result

def decode_unique(data: bytes):
    if len(data) > 1024:
        raise ValueError("input too large")
    return json.loads(data.decode("utf-8"), object_pairs_hook=unique_object)

class JsonPropertyTests(unittest.TestCase):
    def test_default_keeps_final_model(self):
        raw = b'{"model":"other","model":"wanted","embeddings":[[1,2]]}'
        self.assertEqual("wanted", json.loads(raw)["model"])
        self.assertEqual("wanted", json.loads(raw, strict=True)["model"])
        with self.assertRaises(DuplicatePropertyError):
            decode_unique(raw)

    def test_escaped_name_is_not_a_distinct_key(self):
        raw = br'{"model":"other","m\u006fdel":"wanted"}'
        self.assertEqual({"model":"wanted"}, json.loads(raw))
        with self.assertRaises(DuplicatePropertyError):
            decode_unique(raw)

    def test_object_hook_is_already_too_late(self):
        seen = []
        raw = b'{"model":"other","model":"wanted"}'
        def observe(obj):
            seen.append(obj.copy())
            return obj
        json.loads(raw, object_hook=observe)
        self.assertEqual([{"model":"wanted"}], seen)

    def test_nested_duplicate_rejected(self):
        raw = b'{"models":[{"model":"other","model":"wanted"}]}'
        self.assertEqual("wanted", json.loads(raw)["models"][0]["model"])
        with self.assertRaises(DuplicatePropertyError):
            decode_unique(raw)

    def test_members_in_separate_objects_are_independent(self):
        raw = b'{"models":[{"model":"one"},{"model":"two"}],"extension":true}'
        self.assertEqual(json.loads(raw), decode_unique(raw))

    def test_byte_budget_precedes_parse(self):
        with self.assertRaisesRegex(ValueError, "input too large"):
            decode_unique(b" " * 1025)
        self.assertEqual({"model":"wanted"}, decode_unique(b'{"model":"wanted"}'))

if __name__ == "__main__":
    unittest.main(verbosity=2)
