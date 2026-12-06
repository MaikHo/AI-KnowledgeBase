using Microsoft.ML;

/// <summary>Zeigt Gruppenüberlappung beim zeilenweisen Split an rein synthetischen Daten.</summary>
internal static class GruppenSplit
{
    internal static int Ausfuehren()
    {
        var ml = new MLContext(seed: 17);
        var rows = Enumerable.Range(0, 40)
            .SelectMany(group => Enumerable.Range(0, 20).Select(sequence => new Row
            {
                Group = $"G{group:D2}",
                Label = group % 2 == 0,
                Day = (float)sequence,
            }))
            .ToArray();
        var view = ml.Data.LoadFromEnumerable(rows);
        Run("rows", ml.Data.TrainTestSplit(view, testFraction: 0.30, seed: 17));
        Run("groups", ml.Data.TrainTestSplit(view, testFraction: 0.30,
            samplingKeyColumnName: nameof(Row.Group), seed: 17));

        void Run(string name, DataOperationsCatalog.TrainTestData split)
        {
            var train = ml.Data.CreateEnumerable<Row>(split.TrainSet, reuseRowObject: false).ToArray();
            var test = ml.Data.CreateEnumerable<Row>(split.TestSet, reuseRowObject: false).ToArray();
            var lookup = train.GroupBy(x => x.Group).ToDictionary(g => g.Key, g => g.First().Label);
            var known = test.Count(x => lookup.ContainsKey(x.Group));
            var overlap = test.Select(x => x.Group).Distinct().Count(lookup.ContainsKey);
            var correct = test.Count(x => lookup.GetValueOrDefault(x.Group) == x.Label);
            Console.WriteLine($"{name}: train={train.Length}; test={test.Length}; train-groups={lookup.Count}; test-groups={test.Select(x => x.Group).Distinct().Count()}; overlap={overlap}; known-test-rows={known}; correct={correct}; test-positives={test.Count(x => x.Label)}; day-train={train.Min(x => x.Day)}..{train.Max(x => x.Day)}; day-test={test.Min(x => x.Day)}..{test.Max(x => x.Day)}");
            if (name == "groups" && overlap != 0) throw new Exception("Expected disjoint groups.");
            if (name == "rows" && overlap == 0) throw new Exception("Expected row split overlap.");
        }
        return 0;
    }

    private sealed class Row
    {
        public string Group { get; set; } = "";
        public bool Label { get; set; }
        public float Day { get; set; }
    }
}
