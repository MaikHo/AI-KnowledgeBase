"""Synthetic client-side classification only; no HTTP requests or provider execution."""
import json
from pathlib import Path


def classify(case):
    if case["response_status"] != 200:
        return "catalog_unavailable"
    matches = [row for row in case["models"] if row.get("id") == case["target"]]
    if len(matches) > 1:
        return "invalid_catalog"
    if not matches:
        return "unknown_target"
    row = matches[0]
    state = row.get("status", {}).get("value")
    if state == "starting":
        return "registration_pending"
    if state == "failed":
        return "failed"
    if state == "loading":
        return "weight_loading"
    if state == "unloaded":
        return "cold_candidate"
    if state == "loaded" and isinstance(row.get("asleep"), bool):
        return "asleep_candidate" if row["asleep"] else "warm_candidate"
    return "unknown_state"


for fixture in json.loads(Path(__file__).with_name("cases.json").read_text()):
    actual = classify(fixture)
    if actual != fixture["expected"]:
        raise AssertionError((fixture["name"], actual, fixture["expected"]))
    print(f'{fixture["name"]}: {actual}')
