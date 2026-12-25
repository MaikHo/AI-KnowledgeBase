"""Synthetic retrieval accounting: lexical ranks are provided, not fetched."""
from math import hypot, isfinite
from typing import NamedTuple


class Entry(NamedTuple):
    id: str
    revision: int
    vector: tuple[float, ...] | None


CORPUS = (
    Entry("A", 2, (4, 1)),
    Entry("B", 2, (3, 2)),
    Entry("C", 2, (1, 8)),
    Entry("D", 2, None),
    Entry("E", 2, (1, 3)),
)
LEXICAL = ("C", "A")
RELEVANT = {"A", "B", "D"}


def rank(entries: tuple[Entry, ...], cutoff: float | None):
    if cutoff is not None and (not isfinite(cutoff) or not -1 <= cutoff <= 1):
        raise ValueError("Invalid cosine cutoff")
    missing, invalid, below = 0, 0, 0
    semantic = []
    for doc in entries:
        if doc.vector is None:
            missing += 1
            continue
        if doc.revision != 2 or len(doc.vector) != 2 or not all(map(isfinite, doc.vector)):
            invalid += 1
            continue
        norm = hypot(*doc.vector)
        if norm == 0:
            invalid += 1
            continue
        score = doc.vector[0] / norm  # query is the fixed unit vector (1, 0)
        if cutoff is not None and score < cutoff:
            below += 1
            continue
        semantic.append((doc.id, score))
    semantic.sort(key=lambda hit: (-hit[1], hit[0]))
    # Deliberately conservative policy: an invalid snapshot disables this branch.
    # A missing entry or a valid low score is not a corrupt snapshot.
    sem_ids = [] if invalid else [id_ for id_, _ in semantic]
    scores = {}
    for ranking in (LEXICAL, sem_ids):
        for index, id_ in enumerate(ranking, start=1):
            scores[id_] = scores.get(id_, 0.0) + 1 / (60 + index)
    hits = sorted(scores, key=lambda id_: (-scores[id_], id_))
    return missing, invalid, below, hits


def main():
    cases = (
        ("no_cutoff", CORPUS, None, (1, 0, 0, ["A", "C", "B", "E"])),
        ("explicit_cutoff", CORPUS, .75, (1, 0, 2, ["A", "C", "B"])),
        ("all_below", CORPUS, .99, (1, 0, 4, ["C", "A"])),
        ("stale", tuple(e._replace(revision=1) if e.id == "B" else e for e in CORPUS),
         .75, (1, 1, 2, ["C", "A"])),
        ("zero_vector", tuple(e._replace(vector=(0, 0)) if e.id == "B" else e for e in CORPUS),
         .75, (1, 1, 2, ["C", "A"])),
        ("no_cache", tuple(e._replace(vector=None) for e in CORPUS),
         .75, (5, 0, 0, ["C", "A"])),
    )
    for name, entries, limit, expected in cases:
        got = rank(entries, limit)
        assert got == expected, (name, got, expected)
        missing, invalid, below, hits = got
        found = set(hits) & RELEVANT
        false = len(set(hits) - RELEVANT)
        print(f"{name}: missing={missing}, invalid={invalid}, below={below}, hits={','.join(hits)}, recall={len(found)}/{len(RELEVANT)}, false={false}")
    for invalid in (float("nan"), 1.01):
        try:
            rank(CORPUS, invalid)
        except ValueError:
            pass
        else:
            raise AssertionError("Invalid cutoff accepted")
    print("invalid_cutoff: rejected (2/2)")


if __name__ == "__main__":
    main()
