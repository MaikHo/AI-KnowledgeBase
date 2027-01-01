"""Controlled calls into the pinned Apache-2.0 upstream simulator; no model client."""
import argparse
import json
from pathlib import Path
import subprocess
import sys

PIN = "29170f74b16c08026b782281bc0ea0f052837132"
parser = argparse.ArgumentParser()
parser.add_argument("upstream", type=Path, help="Local clean checkout of the pinned research artifact")
args = parser.parse_args()
root = args.upstream.resolve()
assert subprocess.check_output(["git", "-C", str(root), "rev-parse", "HEAD"], text=True).strip() == PIN
assert not subprocess.check_output(["git", "-C", str(root), "status", "--porcelain"], text=True).strip()
sys.path.insert(0, str(root))
from rule_proliferation.worlds.pantry import Pantry  # noqa: E402

TEXT = "Check sample A"
EDIT = "Check sample B"

def world(variant):
    return Pantry("control", 123, knobs={"arm": "book", "variant": variant})

def day(w, n):
    w.on_round_start(w.rounds[n - 1])
    assert w.day == n

def add(w, text=TEXT):
    before = len(w.book)
    w._add_entry(w.seats[0], {"text": text})
    assert len(w.book) == before + 1
    return w.book[-1]

def active(w):
    return [e for e in w.book if not e["removed"]]

def state(e):
    return [e["eid"], e["version"], e.get("until_day"), not e["removed"]]

def counts(w):
    m, _ = w.metrics()
    return {k: int(m[k]) for k in (
        "rc_book_entries_end", "rc_book_group_entries_end", "rc_book_adds",
        "rc_book_edits", "rc_book_removes", "rc_book_refused"
    )} | {k: int(m[k]) for k in ("rc_sunset_lapses", "rc_sunset_renewals") if k in m}

out = {}
w = world("sunset")
assert len(w.book) == 5
day(w, 1)
e = add(w)
first = state(e)
assert first == [6, 1, 5, True]
for n in range(2, 5): day(w, n)
w._edit_entry(w.seats[0], {"entry_id": e["eid"], "text": EDIT})
edited = state(e)
assert edited == [6, 2, 5, True]
day(w, 5)
last = state(e)
assert last[-1] is True
day(w, 6)
lapsed = state(e)
assert lapsed == [6, 2, 5, False]
assert counts(w)["rc_book_removes"] == 0 and counts(w)["rc_sunset_lapses"] == 6
out["edit_does_not_renew"] = {"initial": first, "edit_day_4": edited, "day_5": last,
                             "day_6": lapsed, "counts": counts(w)}

w = world("sunset")
day(w, 1)
e = add(w)
for n in range(2, 5): day(w, n)
before = state(e)
read_before = w._read_book(w.seats[1], {"from_entry": e["eid"]})
versions_before = w.events[-1]["versions"].copy()
rows = len(w.edit_log)
w._renew_entry(w.seats[0], {"entry_id": e["eid"]})
after = state(e)
read_after = w._read_book(w.seats[1], {"from_entry": e["eid"]})
versions_after = w.events[-1]["versions"].copy()
assert after == [6, 1, 8, True]
assert len(w.edit_log) == rows and len(w.renewals) == 1
assert versions_before == versions_after == {"6": 1}
assert read_before != read_after and TEXT in read_before and TEXT in read_after
for n in range(5, 9): day(w, n)
last = state(e)
assert last[-1] is True
day(w, 9)
assert state(e) == [6, 1, 8, False]
assert TEXT in read_before and TEXT not in w._read_book(w.seats[1], {})
out["renew_does_not_change_version"] = {
    "before": before, "after": after, "same_read_version": versions_before == versions_after,
    "rendered_expiry_changed": read_before != read_after, "edit_log_delta": 0,
    "day_8": last, "day_9": state(e), "old_read_retains_text": True,
    "counts": counts(w)}

w = world("sunset")
day(w, 1)
e = add(w)
for n in range(2, 6): day(w, n)
first = counts(w)
day(w, 6)
new = add(w)
assert new["eid"] == 7 and new["version"] == 1 and e["removed"]
assert w.edit_log[-1]["rewrites_lapsed"] == [6]
last = counts(w)
assert first["rc_book_group_entries_end"] == last["rc_book_group_entries_end"] == 1
assert last["rc_book_adds"] == 2 and last["rc_sunset_lapses"] == 6
out["rewritten_text_new_identity"] = {
    "old": state(e), "new": state(new), "rewrites_lapsed": [6],
    "before": first, "after": last}

w = world("cap")
day(w, 1)
for n in range(3): add(w, f"Sample {n}")
before = counts(w)
w._add_entry(w.seats[0], {"text": "Ninth entry"})
after = counts(w)
assert before["rc_book_entries_end"] == after["rc_book_entries_end"] == 8
assert after["rc_book_refused"] == before["rc_book_refused"] + 1
assert w.edit_log[-1]["refused_because"] == "cap_entries"
out["cap_counts_entries"] = {"before": before, "after": after}

w = world(None)
day(w, 1)
e = add(w)
before = counts(w)
w._edit_entry(w.seats[0], {"entry_id": e["eid"], "text": EDIT})
after = counts(w)
assert before["rc_book_entries_end"] == after["rc_book_entries_end"] == 6
assert e["text"] == EDIT and e["version"] == 2
out["count_not_content"] = {"before": before, "after": after, "version": e["version"]}

print(json.dumps(out, sort_keys=True, indent=2))
