"""Independent formula reference for the nine declared synthetic inputs, not an ML SDK."""
import json
import math
from pathlib import Path

fixture = json.loads(Path(__file__).with_name("coverage-cases.json").read_text())


def loss(row):
    p = float(row["probability"])
    p_correct = p if row["label"] else 1 - p
    if math.isnan(p_correct) or p_correct < 0:
        return math.nan
    if p_correct == 0:
        return math.inf
    return -math.log2(p_correct)


def format_loss(value):
    if math.isnan(value):
        return "NaN"
    if math.isinf(value):
        return "Infinity" if value > 0 else "-Infinity"
    return f"{value:.6f}"


for case in fixture["cases"]:
    rows = fixture["base"] + ([case["extra"]] if case["extra"] else [])
    accepted = [r for r in rows if math.isfinite(float(r["score"]))]
    accuracy = sum((float(r["score"]) > 0) == r["label"] for r in accepted) / len(accepted)
    pairs = [(float(p["score"]), float(n["score"])) for p in accepted if p["label"]
             for n in accepted if not n["label"]]
    auc = sum(1 if p > n else .5 if p == n else 0 for p,n in pairs) / len(pairs)
    logloss = format_loss(sum(map(loss, accepted)) / len(accepted))
    host = "accept" if all(math.isfinite(float(r["score"])) and math.isfinite(float(r["probability"]))
                           and 0 <= float(r["probability"]) <= 1 for r in rows) else "reject"
    assert (len(accepted), f"{accuracy:.2f}", auc, logloss, host) == (
        case["counted"], case["accuracy"], 1, case["logloss"], case["host"]), case["id"]
    print(f'{case["id"]}: supplied={len(rows)}; counted={len(accepted)}; acc={accuracy:.2f}; unc={accuracy:.2f}; auc={auc:.2f}; logloss={logloss}; host={host}')
