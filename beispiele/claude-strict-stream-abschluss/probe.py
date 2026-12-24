"""Synthetic event projection; no provider, SSE parser or tool executes here."""
import json
from pathlib import Path


def unique_pairs(pairs):
    out = {}
    for key, value in pairs:
        if key in out:
            raise ValueError("duplicate key")
        out[key] = value
    return out


def valid(block):
    if not block["closed"] or block["name"] != "read_status":
        return False
    try:
        args = json.loads(block["input"], object_pairs_hook=unique_pairs)
    except (ValueError, TypeError):
        return False
    return args == {"id": "T-1"}


def evaluate(events):
    blocks = {}
    error, terminal, reason = False, False, None
    for event in events:
        if terminal:
            error = True
            break
        kind, index = event["type"], event.get("index")
        block = blocks.get(index)
        if kind == "content_block_start":
            if reason is not None or type(index) is not int or index < 0 or index in blocks or not event.get("id") or not event.get("name"):
                error = True
            else:
                blocks[index] = dict(id=event["id"], name=event["name"], input="", closed=False)
        elif kind == "content_block_delta":
            part = event.get("text")
            if reason is not None or block is None or block["closed"] or not isinstance(part, str) or len(block["input"] + part) > 1024:
                error = True
            else:
                block["input"] += part
        elif kind == "content_block_stop":
            if reason is not None or block is None or block["closed"]:
                error = True
            else:
                block["closed"] = True
        elif kind == "message_delta":
            if reason is not None or event.get("reason") is None:
                error = True
            else:
                reason = event["reason"]
        elif kind == "message_stop":
            terminal = True
        else:
            error = True
    ordered = [blocks[index] for index in sorted(blocks)]
    early = [block["id"] for block in ordered if valid(block)]
    accepted = early if (not error and terminal and reason == "tool_use" and ordered
                         and all(valid(block) for block in ordered) and len(set(early)) == len(ordered)) else []
    return accepted, early


cases = json.loads(Path(__file__).with_name("cases.json").read_text())
for case in cases:
    accepted, early = evaluate(case["events"])
    if accepted != case["expected"] or early != case["earlyExpected"]:
        raise AssertionError(case["name"])
    print(f'{case["name"]}: admitted={len(accepted)}; early={len(early)}; observed-server={case["observedServerEffects"]}')
print(f"{len(cases)}/{len(cases)} OK (synthetic proposals, no tools executed)")
