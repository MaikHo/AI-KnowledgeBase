"""Synthetisches Entscheidungsorakel, nicht OpenCode und keine Sandbox."""
import json
from pathlib import Path


def last_match(rules, action, resource):
    for rule_action, rule_resource, effect in reversed(rules):
        if action == "artifact_publish" and effect == "allow" and rule_action != action:
            continue
        if rule_action in ("*", action) and rule_resource in ("*", resource):
            return effect
    return "ask"


def decide(case):
    effects = []
    for resource in case["resources"]:
        base = last_match(case["agent"] + case["session"], case["action"], resource)
        # Saved approvals fill an ask, never re-order an explicit allow or deny.
        effects.append(last_match(case["saved"], case["action"], resource) if base == "ask" else base)
    return "deny" if "deny" in effects else "ask" if "ask" in effects else "allow"


for case in json.loads(Path(__file__).with_name("cases.json").read_text(encoding="utf-8")):
    actual = decide(case)
    if actual != case["expected"]:
        raise AssertionError((case["id"], actual, case["expected"]))
    print(f'{case["id"]}: {actual}')
