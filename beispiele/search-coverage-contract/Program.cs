using System.Text.Json;

static bool Count(JsonElement obj, string name, out int value)
{
    value = 0;
    return obj.ValueKind == JsonValueKind.Object &&
        obj.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.Number &&
        item.TryGetInt32(out value) && value >= 0;
}

static bool StringValue(JsonElement obj, string name, out string? value)
{
    value = null;
    if (obj.ValueKind != JsonValueKind.Object || !obj.TryGetProperty(name, out var item) ||
        item.ValueKind != JsonValueKind.String) return false;
    value = item.GetString();
    return true;
}

static string Classify(string raw, JsonElement plan)
{
    try
    {
        using var doc = JsonDocument.Parse(raw, new JsonDocumentOptions { AllowDuplicateProperties = false });
        var data = doc.RootElement;
        if (data.ValueKind != JsonValueKind.Object ||
            !data.TryGetProperty("timed_out", out var timedOut) ||
            timedOut.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return "invalid";
        var hasEarly = data.TryGetProperty("terminated_early", out var early);
        if (hasEarly && early.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return "invalid";
        if (!data.TryGetProperty("_shards", out var shards) ||
            !Count(shards, "total", out var total) || !Count(shards, "successful", out var success) ||
            !Count(shards, "skipped", out var skipped) || !Count(shards, "failed", out var failed) ||
            (long)success + failed > total || skipped > success ||
            !data.TryGetProperty("hits", out var hits) || hits.ValueKind != JsonValueKind.Object ||
            !hits.TryGetProperty("hits", out var returned) || returned.ValueKind != JsonValueKind.Array) return "invalid";
        foreach (var hit in returned.EnumerateArray())
            if (!StringValue(hit, "_index", out var index) || string.IsNullOrEmpty(index) ||
                !StringValue(hit, "_id", out var id) || string.IsNullOrEmpty(id)) return "invalid";
        var hasCount = hits.TryGetProperty("total", out var count);
        int hitCount = 0;
        string? relation = null;
        if (hasCount && (!Count(count, "value", out hitCount) ||
            !StringValue(count, "relation", out relation) || relation is not ("eq" or "gte"))) return "invalid";
        var size = plan.GetProperty("size").GetInt32();
        var length = returned.GetArrayLength();
        if (relation == "eq" && hitCount < length || length > size) return "invalid";
        if (data.TryGetProperty("error", out _) || timedOut.GetBoolean() || (hasEarly && early.GetBoolean()))
            return "partial_or_unknown";
        if (!plan.GetProperty("scope_verified").GetBoolean() || total != plan.GetProperty("expected_shards").GetInt32() ||
            total == 0 || success != total || failed != 0) return "partial_or_unknown";
        var expectedClusters = plan.GetProperty("expected_clusters").GetInt32();
        var hasClusters = data.TryGetProperty("_clusters", out var clusters);
        if (expectedClusters > 0 || hasClusters)
        {
            if (!hasClusters || !Count(clusters, "total", out var cTotal) ||
                !Count(clusters, "successful", out var cSuccess) || cTotal != expectedClusters || cSuccess != cTotal)
                return "partial_or_unknown";
            foreach (var key in new[] { "skipped", "running", "partial", "failed" })
                if (!Count(clusters, key, out var c) || c != 0) return "partial_or_unknown";
        }
        if (size == 0) return "count_only";
        if (length > 0) return "hits";
        if (plan.GetProperty("from").GetInt32() != 0) return "empty_page";
        if (!hasCount || relation != "eq") return "no_exact_count";
        return hitCount == 0 ? "complete_no_hit" : "partial_or_unknown";
    }
    catch (JsonException) { return "invalid"; }
}

using var cases = JsonDocument.Parse(File.ReadAllText(args.Length == 1 ? args[0] : "cases.json"));
int passed = 0;
foreach (var item in cases.RootElement.EnumerateArray())
{
    var name = item.GetProperty("name").GetString();
    var expected = item.GetProperty("expected").GetString();
    var actual = Classify(item.GetProperty("response").GetString()!, item.GetProperty("plan"));
    if (actual != expected) throw new InvalidOperationException($"{name}: {actual}, expected {expected}");
    Console.WriteLine($"{name} {actual}");
    passed++;
}
Console.WriteLine($"{passed}/{cases.RootElement.GetArrayLength()} cases passed");
