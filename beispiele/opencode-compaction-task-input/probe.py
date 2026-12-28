"""Synthetic retention policy model, not OpenCode's runtime or tokenizer.

Weights are given test data. This only models the task-input classification,
whole-message budget boundary, and the summary-tail tie-breaker when all fit.
"""

from dataclasses import dataclass
import unittest


@dataclass(frozen=True)
class Entry:
    name: str
    kind: str
    weight: int
    source: str = ""


def eligible(entry: Entry, include_automation: bool) -> bool:
    return entry.kind == "user" or (
        include_automation and (entry.kind, entry.source) == ("synthetic", "automation")
    )


def retained_ids(entries: list[Entry], budget: int, include_automation: bool) -> list[str]:
    """Illustrate the newest contiguous suffix of eligible task inputs."""
    tasks = [entry for entry in entries if eligible(entry, include_automation)]
    retained = []
    remaining = budget
    for entry in reversed(tasks):
        if entry.weight > remaining:
            break
        retained.insert(0, entry.name)
        remaining -= entry.weight
    return retained


def all_fit_tail(entries: list[Entry], include_automation: bool) -> list[str]:
    """Only the all-fit tie-breaker without a previous retained summary."""
    candidates = [i for i, entry in enumerate(entries) if eligible(entry, include_automation)]
    if candidates and candidates[-1] > 0:
        return [entry.name for entry in entries[candidates[-1]:]]
    return []


class RetentionContract(unittest.TestCase):
    def test_automation_only_native_trigger(self):
        entries = [Entry("scheduled", "synthetic", 4, "automation")]
        self.assertEqual(retained_ids(entries, 10, False), [])
        self.assertEqual(retained_ids(entries, 10, True), ["scheduled"])

    def test_only_automation_source_qualifies(self):
        entries = [Entry("human", "user", 3), Entry("shell", "synthetic", 2, "shell"),
                   Entry("scheduled", "synthetic", 4, "automation"),
                   Entry("other", "synthetic", 2), Entry("reply", "assistant", 3)]
        self.assertEqual(retained_ids(entries, 10, True), ["human", "scheduled"])
        self.assertEqual(retained_ids(entries, 10, False), ["human"])

    def test_budget_is_suffix_not_all_tasks(self):
        entries = [Entry("old", "user", 5), Entry("scheduled", "synthetic", 4, "automation")]
        self.assertEqual(retained_ids(entries, 4, True), ["scheduled"])
        self.assertEqual(retained_ids(entries, 3, True), [])

    def test_oversized_newest_is_not_silently_truncated(self):
        entries = [Entry("old", "user", 1), Entry("large", "synthetic", 11, "automation")]
        self.assertEqual(retained_ids(entries, 10, True), [])

    def test_all_fit_summary_tail_starts_at_latest_task(self):
        entries = [Entry("first", "user", 2), Entry("reply", "assistant", 2),
                   Entry("scheduled", "synthetic", 3, "automation"),
                   Entry("answer", "assistant", 2)]
        self.assertEqual(all_fit_tail(entries, False), [])
        self.assertEqual(all_fit_tail(entries, True), ["scheduled", "answer"])

    def test_one_exchange_does_not_guarantee_verbatim_tail(self):
        entries = [Entry("scheduled", "synthetic", 3, "automation"), Entry("answer", "assistant", 2)]
        self.assertEqual(all_fit_tail(entries, True), [])
        self.assertEqual(retained_ids(entries, 10, True), ["scheduled"])


if __name__ == "__main__":
    unittest.main(verbosity=2)
