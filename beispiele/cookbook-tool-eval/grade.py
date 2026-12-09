"""Offline fixture, with no external tools or SDK."""
import json
from pathlib import Path


def grade(case):
    expected, observed = case["expected"], case["observed"]
    owner = {}

    def assign(index, visited):
        wanted = expected[index]
        for call in observed:
            key = call["id"]
            if (key in visited or call["status"] != "completed"
                    or call["name"] != wanted["name"]
                    or any(call["args"].get(k) != v for k, v in wanted["args"].items())):
                continue
            visited.add(key)
            if key not in owner or assign(owner[key], visited):
                owner[key] = index
                return True
        return False

    count = sum(assign(i, set()) for i in range(len(expected)))
    total = max(len(expected), len(observed))
    unique = len({c["id"] for c in observed}) == len(observed)
    allowed = all(c["name"] == "lookup_doc" for c in observed)
    return [count, total, unique and allowed and count == total]


if __name__ == "__main__":
    cases = json.loads(Path(__file__).with_name("cases.json").read_text(encoding="utf-8"))
    for case in cases:
        got = grade(case)
        if got != case["out"]:
            raise SystemExit(f'{case["id"]}: {got} != {case["out"]}')
        print(f'{case["id"]} {got[0]}/{got[1]} {str(got[2]).lower()}')
