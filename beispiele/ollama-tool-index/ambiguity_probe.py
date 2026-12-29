"""Small assignment counterexample; not an OpenCode parser or a provider."""
import itertools
import json
import unittest


def possible_assignments(open_calls, suffixes):
    """Enumerate one final fragment per call, enforcing supplied ID and index."""
    solutions = []
    for order in itertools.permutations(open_calls):
        if len(order) != len(suffixes):
            continue
        result = {}
        for (call_id, index, prefix), (fragment_id, fragment_index, text) in zip(order, suffixes):
            if fragment_id is not None and fragment_id != call_id:
                break
            if fragment_index != index:
                break
            try:
                payload = json.loads(prefix + text)
            except json.JSONDecodeError:
                break
            if not isinstance(payload, dict) or set(payload) != {"item"} or not isinstance(payload["item"], str):
                break
            result[call_id] = payload["item"]
        else:
            solutions.append(result)
    return solutions


class Probe(unittest.TestCase):
    def setUp(self):
        self.shared = [("a", 0, '{"item":"'), ("b", 0, '{"item":"')]

    def test_two_assignments_both_valid(self):
        result = possible_assignments(self.shared, [(None, 0, 'north"}'), (None, 0, 'south"}')])
        self.assertCountEqual(result, [{"a": "north", "b": "south"}, {"a": "south", "b": "north"}])

    def test_explicit_id(self):
        self.assertEqual(possible_assignments(self.shared, [("b", 0, 'north"}'), ("a", 0, 'south"}')]),
                         [{"b": "north", "a": "south"}])

    def test_distinct_index(self):
        calls = [("a", 0, '{"item":"'), ("b", 1, '{"item":"')]
        self.assertEqual(possible_assignments(calls, [(None, 1, 'north"}'), (None, 0, 'south"}')]),
                         [{"b": "north", "a": "south"}])

    def test_invalid_json(self):
        self.assertEqual(possible_assignments(self.shared, [("a", 0, 'north'), ("b", 0, 'south"}')]), [])

    def test_unknown_id(self):
        self.assertEqual(possible_assignments(self.shared, [("x", 0, 'north"}'), ("b", 0, 'south"}')]), [])


if __name__ == "__main__":
    unittest.main(verbosity=2)
