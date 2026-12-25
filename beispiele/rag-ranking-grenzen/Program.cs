using System.Globalization;

// The lexical ranking and relevance labels are inputs, not model or FTS results.
Entry[] corpus = [
    new("A", 2, [4, 1]), new("B", 2, [3, 2]), new("C", 2, [1, 8]),
    new("D", 2, null), new("E", 2, [1, 3])
];
string[] lexical = ["C", "A"];
var relevant = new HashSet<string>(["A", "B", "D"], StringComparer.Ordinal);

Result Rank(Entry[] entries, double? cutoff)
{
    if (cutoff is { } c && (!double.IsFinite(c) || c is < -1 or > 1))
        throw new ArgumentOutOfRangeException(nameof(cutoff));
    int missing = 0, invalid = 0, below = 0;
    var semantic = new List<(string Id, double Score)>();
    foreach (var e in entries)
    {
        if (e.Vector is null) { missing++; continue; }
        if (e.Revision != 2 || e.Vector.Length != 2 || e.Vector.Any(x => !double.IsFinite(x)))
        { invalid++; continue; }
        double norm = Math.Sqrt(e.Vector.Sum(x => x * x));
        if (norm == 0) { invalid++; continue; }
        double score = e.Vector[0] / norm; // fixed query (1, 0)
        if (cutoff is { } minimum && score < minimum) { below++; continue; }
        semantic.Add((e.Id, score));
    }

    // Conservative example policy: invalid snapshot disables the branch.
    // Missing and below-cutoff are separate and do not invalidate valid entries.
    var semIds = invalid == 0
        ? semantic.OrderByDescending(x => x.Score).ThenBy(x => x.Id, StringComparer.Ordinal).Select(x => x.Id).ToArray()
        : [];
    var scores = new Dictionary<string, double>(StringComparer.Ordinal);
    foreach (var order in new[] { lexical, semIds })
        for (int i = 0; i < order.Length; i++)
            scores[order[i]] = scores.GetValueOrDefault(order[i]) + 1d / (61 + i);
    return new(missing, invalid, below,
        scores.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key).ToArray());
}

var cases = new (string Name, Entry[] Data, double? Cutoff, Result Expected)[]
{
    ("no_cutoff", corpus, null, new(1,0,0,["A","C","B","E"])),
    ("explicit_cutoff", corpus, .75, new(1,0,2,["A","C","B"])),
    ("all_below", corpus, .99, new(1,0,4,["C","A"])),
    ("stale", corpus.Select(e => e.Id == "B" ? e with { Revision = 1 } : e).ToArray(), .75, new(1,1,2,["C","A"])),
    ("zero_vector", corpus.Select(e => e.Id == "B" ? e with { Vector = [0,0] } : e).ToArray(), .75, new(1,1,2,["C","A"])),
    ("no_cache", corpus.Select(e => e with { Vector = null }).ToArray(), .75, new(5,0,0,["C","A"]))
};
foreach (var (name, data, cutoff, expected) in cases)
{
    var got = Rank(data, cutoff);
    if (got.Missing != expected.Missing || got.Invalid != expected.Invalid || got.Below != expected.Below ||
        !got.Hits.SequenceEqual(expected.Hits)) throw new InvalidOperationException(name);
    int found = got.Hits.Count(relevant.Contains);
    int falseHits = got.Hits.Length - found;
    Console.WriteLine(FormattableString.Invariant(
        $"{name}: missing={got.Missing}, invalid={got.Invalid}, below={got.Below}, hits={string.Join(',',got.Hits)}, recall={found}/{relevant.Count}, false={falseHits}"));
}
foreach (double cutoff in new[] {double.NaN, 1.01})
{
    try { Rank(corpus, cutoff); throw new InvalidOperationException("Invalid cutoff accepted"); }
    catch (ArgumentOutOfRangeException) { }
}
Console.WriteLine("invalid_cutoff: rejected (2/2)");

sealed record Entry(string Id, int Revision, double[]? Vector);
sealed record Result(int Missing, int Invalid, int Below, string[] Hits);
