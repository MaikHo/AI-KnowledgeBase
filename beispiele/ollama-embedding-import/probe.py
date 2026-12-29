"""Synthetic import policy; no Ollama/model/network/SDK is invoked."""
import math
import unittest


def accept_batch(route, request, status, response, expected_dim):
    """Fail closed for this particular strict, native text-import profile."""
    if route != "/api/embed" or request.get("truncate") is not False:
        return False
    texts = request.get("input")
    if not isinstance(texts, list) or not texts or not all(
        isinstance(text, str) and text.strip() for text in texts
    ):
        return False
    if status != 200 or request.get("dimensions") != expected_dim:
        return False
    embeddings = response.get("embeddings")
    if not isinstance(embeddings, list) or len(embeddings) != len(texts):
        return False
    for vector in embeddings:
        if not isinstance(vector, list) or len(vector) != expected_dim:
            return False
        if not all(type(value) in (float, int) and math.isfinite(value) for value in vector):
            return False
        if not any(value != 0 for value in vector):
            return False
    # A true result is a structural/contract check, not an inference attestation.
    # Model identity/revision, source revision and atomic index publication are separate.
    return True


class ImportContract(unittest.TestCase):
    def setUp(self):
        self.req = {"model": "fixture", "truncate": False,
                    "input": ["alpha", "beta"], "dimensions": 2}
        self.reply = {"embeddings": [[1.0, 0.0], [0.0, 1.0]],
                      "prompt_eval_count": 8}

    def accepted(self, request=None, response=None, status=200, route="/api/embed"):
        return accept_batch(route, self.req if request is None else request,
                            status, self.reply if response is None else response, 2)

    def test_strict_native_shape(self):
        self.assertTrue(self.accepted())

    def test_compat_route_not_equivalent_even_with_extra_flag(self):
        self.assertFalse(self.accepted(route="/v1/embeddings"))

    def test_missing_or_enabled_truncation(self):
        for request in ({k: v for k, v in self.req.items() if k != "truncate"},
                        self.req | {"truncate": True}):
            self.assertFalse(self.accepted(request=request))

    def test_any_error_rejects_batch(self):
        for status in (400, 413, 500):
            self.assertFalse(self.accepted(status=status))

    def test_response_under_and_over_count(self):
        for vectors in ([[1, 0]], [[1, 0], [0, 1], [1, 0]]):
            self.assertFalse(self.accepted(response={"embeddings": vectors}))

    def test_wrong_dimension_even_with_correct_count(self):
        self.assertFalse(self.accepted(response={"embeddings": [[1], [0, 1]]}))

    def test_invalid_or_zero_vectors(self):
        for vector in ([0, 0], [float("nan"), 1], [1, float("inf")], [True, 1]):
            self.assertFalse(self.accepted(response={"embeddings": [vector, [0, 1]]}))

    def test_aggregate_does_not_identify_per_chunk_token_counts(self):
        complete_counts = (4, 4)
        one_shorter_one_longer = (2, 6)
        self.assertNotEqual(complete_counts, one_shorter_one_longer)
        self.assertEqual(sum(complete_counts), sum(one_shorter_one_longer))
        # Two hypothetical distributions are indistinguishable by this field;
        # it is not used as a completeness certificate.
        self.assertTrue(self.accepted())

    def test_empty_chunk_rejected_before_publication(self):
        self.assertFalse(self.accepted(request=self.req | {"input": ["alpha", " "]}))


if __name__ == "__main__":
    unittest.main()
