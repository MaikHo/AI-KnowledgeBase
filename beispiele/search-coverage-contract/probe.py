"""Conservative application contract for synthetic synchronous search responses."""
import json
from pathlib import Path


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"duplicate key: {key}")
        result[key] = value
    return result


def nonnegative(x):
    return type(x) is int and 0 <= x <= 2**31 - 1


def classify(raw, plan):
    try:
        data = json.loads(raw, object_pairs_hook=unique_object,
                          parse_constant=lambda _: (_ for _ in ()).throw(ValueError()))
        if type(data) is not dict:
            return "invalid"
        # This is a conservative host contract, not the complete Elasticsearch API.
        if type(data.get("timed_out")) is not bool:
            return "invalid"
        if "terminated_early" in data and type(data["terminated_early"]) is not bool:
            return "invalid"
        shards = data.get("_shards")
        hits = data.get("hits")
        if type(shards) is not dict or type(hits) is not dict or type(hits.get("hits")) is not list:
            return "invalid"
        if any(not nonnegative(shards.get(k)) for k in ("total", "successful", "skipped", "failed")):
            return "invalid"
        total, success, skipped, failed = (shards[k] for k in ("total", "successful", "skipped", "failed"))
        if success + failed > total or skipped > success:
            return "invalid"
        returned = hits["hits"]
        if any(type(h) is not dict or type(h.get("_index")) is not str or type(h.get("_id")) is not str
               or not h["_index"] or not h["_id"] for h in returned):
            return "invalid"
        count = hits.get("total")
        if "total" in hits and (type(count) is not dict or not nonnegative(count.get("value"))
                                or count.get("relation") not in ("eq", "gte")):
            return "invalid"
        if count is not None and count["relation"] == "eq" and count["value"] < len(returned):
            return "invalid"
        if len(returned) > plan["size"]:
            return "invalid"
        if "error" in data or data["timed_out"] or data.get("terminated_early", False):
            return "partial_or_unknown"
        if not plan["scope_verified"] or total != plan["expected_shards"] or total == 0 or success != total or failed:
            return "partial_or_unknown"
        if plan["expected_clusters"] > 0 or "_clusters" in data:
            clusters = data.get("_clusters")
            fields = ("total", "successful", "skipped", "running", "partial", "failed")
            if type(clusters) is not dict or any(not nonnegative(clusters.get(k)) for k in fields):
                return "partial_or_unknown"
            if clusters["total"] != plan["expected_clusters"] or clusters["successful"] != clusters["total"] or any(
                clusters[k] for k in fields[2:]
            ):
                return "partial_or_unknown"
        if plan["size"] == 0:
            return "count_only"
        if returned:
            return "hits"
        if plan["from"] != 0:
            return "empty_page"
        if count is None or count["relation"] != "eq":
            return "no_exact_count"
        return "complete_no_hit" if count["value"] == 0 else "partial_or_unknown"
    except (ValueError, TypeError, KeyError):
        return "invalid"


if __name__ == "__main__":
    fixtures = json.loads(Path(__file__).with_name("cases.json").read_text())
    for case in fixtures:
        actual = classify(case["response"], case["plan"])
        assert actual == case["expected"], (case["name"], actual, case["expected"])
        print(case["name"], actual)
    print(f"{len(fixtures)}/{len(fixtures)} cases passed")
