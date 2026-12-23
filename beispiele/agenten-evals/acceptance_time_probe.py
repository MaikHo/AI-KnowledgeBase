"""Deterministic fixtures for comparing elapsed time and verified acceptance.
No model, benchmark hardware, network, or external dependencies."""
from dataclasses import dataclass
from fractions import Fraction
from math import ceil
from statistics import median, mean
import unittest


@dataclass(frozen=True)
class Attempt:
    trial: str
    outcome: str
    elapsed: int
    accepted_at: int | None
    tokens: int | None


def summarize(expected_trials, records, deadline):
    """Fixed observation cohort. Missing records are not silently dropped."""
    expected = tuple(expected_trials)
    rows = tuple(records)
    if not expected or len(set(expected)) != len(expected):
        raise ValueError("invalid cohort")
    if len(rows) != len(expected) or {r.trial for r in rows} != set(expected):
        raise ValueError("missing/duplicate trial")
    if deadline <= 0:
        raise ValueError("invalid deadline")
    for r in rows:
        if r.outcome not in {"accepted", "failed", "timeout"} or r.elapsed < 0:
            raise ValueError("unknown or invalid outcome")
        if (r.outcome == "accepted") != (r.accepted_at is not None):
            raise ValueError("inconsistent acceptance")
        if r.accepted_at is not None and not 0 <= r.accepted_at <= r.elapsed:
            raise ValueError("invalid acceptance time")
        if r.tokens is not None and r.tokens < 0:
            raise ValueError("invalid token count")
    times = sorted(r.accepted_at for r in rows
                   if r.accepted_at is not None and r.accepted_at <= deadline)
    return {
        "n": len(rows),
        "accepted_times": times,
        "success_fraction": Fraction(len(times), len(rows)),
        "success_only_median": median(times) if times else None,
        "total_tokens": (sum(r.tokens for r in rows)
                         if all(r.tokens is not None for r in rows) else None),
        "late_acceptances": sum(r.accepted_at is not None
                                and r.accepted_at > deadline for r in rows),
    }


def time_to_fraction(summary, fraction):
    """First observed time with this fraction of the full cohort accepted."""
    if not 0 < fraction <= 1:
        raise ValueError("fraction outside (0,1]")
    required = ceil(fraction * summary["n"])
    times = summary["accepted_times"]
    return times[required - 1] if len(times) >= required else None


IDS = ("a", "b", "c", "d")
SERIAL = tuple(Attempt(i, "accepted", t, t, 100)
               for i, t in zip(IDS, (6, 7, 8, 9)))
PARALLEL = (
    Attempt("a", "accepted", 2, 2, 130),
    Attempt("b", "accepted", 3, 3, 160),
    Attempt("c", "timeout", 10, None, 180),
    Attempt("d", "failed", 1, None, 25),
)


class MetricTests(unittest.TestCase):
    def test_success_only_median_hides_failures(self):
        serial = summarize(IDS, SERIAL, 10)
        parallel = summarize(IDS, PARALLEL, 10)
        self.assertEqual(serial["success_only_median"], 7.5)
        self.assertEqual(parallel["success_only_median"], 2.5)
        self.assertEqual(serial["success_fraction"], 1)
        self.assertEqual(parallel["success_fraction"], Fraction(1, 2))
        self.assertEqual(serial["total_tokens"], 400)
        self.assertEqual(parallel["total_tokens"], 495)

    def test_fixed_reliability_threshold(self):
        serial = summarize(IDS, SERIAL, 10)
        parallel = summarize(IDS, PARALLEL, 10)
        self.assertEqual(time_to_fraction(serial, Fraction(3, 4)), 8)
        self.assertIsNone(time_to_fraction(parallel, Fraction(3, 4)))
        self.assertEqual(time_to_fraction(parallel, Fraction(1, 2)), 3)

    def test_late_acceptance_and_unknown_tokens(self):
        rows = (Attempt("a", "accepted", 12, 12, 20),
                Attempt("b", "failed", 4, None, None))
        result = summarize(("a", "b"), rows, 10)
        self.assertEqual(result["success_fraction"], 0)
        self.assertEqual(result["late_acceptances"], 1)
        self.assertIsNone(result["success_only_median"])
        self.assertIsNone(result["total_tokens"])

    def test_missing_duplicate_or_running_trial_rejected(self):
        for rows in (SERIAL[:-1], (*SERIAL[:-1], SERIAL[0]),
                     (*SERIAL[:-1], Attempt("d", "running", 5, None, 0))):
            with self.subTest(rows=rows), self.assertRaises(ValueError):
                summarize(IDS, rows, 10)

    def test_mean_normalized_quality_not_per_task_success_rate(self):
        uneven = (Fraction(100, 100), Fraction(90, 100))
        even = (Fraction(95, 100), Fraction(95, 100))
        self.assertEqual(mean(uneven), mean(even))
        threshold = Fraction(95, 100)
        self.assertEqual(sum(v >= threshold for v in uneven), 1)
        self.assertEqual(sum(v >= threshold for v in even), 2)


if __name__ == "__main__":
    unittest.main(verbosity=2)
