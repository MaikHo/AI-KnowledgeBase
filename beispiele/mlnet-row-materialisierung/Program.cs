using Microsoft.ML;

var ml = new MLContext(seed: 1);
var source = new[] { new Row { Id = 1, Score = 10 }, new Row { Id = 2, Score = 20 }, new Row { Id = 3, Score = 30 } };
var passes = 0;
var reads = 0;
IEnumerable<Row> ReadSource()
{
    passes++;
    foreach (var row in source)
    {
        reads++;
        yield return row;
    }
}

var view = ml.Data.LoadFromEnumerable(ReadSource());
var reused = ml.Data.CreateEnumerable<Row>(view, reuseRowObject: true);
var fresh = ml.Data.CreateEnumerable<Row>(view, reuseRowObject: false);
Require(passes == 0 && reads == 0, "Creating view/enumerables does not read rows");
Console.WriteLine("construction: passes=0; reads=0");

var immediate = new List<(int, float)>();
var retained = new List<Row>();
foreach (var row in reused)
{
    immediate.Add((row.Id, row.Score));
    retained.Add(row);
}
Require(immediate.SequenceEqual(new[] { (1, 10f), (2, 20f), (3, 30f) }) &&
        retained.All(r => ReferenceEquals(r, retained[0])) && retained.All(r => r.Id == 3 && r.Score == 30),
    "Reuse updates same object, snapshots taken during enumeration retain original values");
Console.WriteLine($"reuse-stream: observed={Pairs(immediate)}; retained={Rows(retained)}; distinct=1");

var array = reused.ToArray();
Require(array.Length == 3 && array.All(r => ReferenceEquals(r, array[0])) &&
        array.All(r => r.Id == 3 && r.Score == 30) && !ReferenceEquals(array[0], retained[0]),
    "ToArray preserves references and a separate enumeration has its own row");
Console.WriteLine($"reuse-array: retained={Rows(array)}; distinct=1; new-enumeration-object=true");

var copies = fresh.ToArray();
Require(copies.Select(r => r.Id).SequenceEqual(new[] { 1, 2, 3 }) &&
        copies.Select(r => r.Score).SequenceEqual(new[] { 10f, 20f, 30f }) &&
        copies.Distinct(ReferenceEqualityComparer.Instance).Count() == 3 &&
        !ReferenceEquals(copies[0], source[0]), "No reuse creates new output row for each input");
Console.WriteLine($"fresh-array: retained={Rows(copies)}; distinct=3");

var snapshots = reused.Select(r => (r.Id, r.Score)).ToArray();
Require(snapshots.SequenceEqual(new[] { (1, 10f), (2, 20f), (3, 30f) }), "Immediate scalar projection is stable");
Console.WriteLine($"scalar-projection: retained={Pairs(snapshots)}");

// Deliberate negative control: the input violates IDataView's stable-repeat contract.
source[0].Score = 99;
var afterMutation = fresh.ToArray();
Require(copies[0].Score == 10 && snapshots[0].Score == 10 && afterMutation[0].Score == 99 &&
        afterMutation.Skip(1).Select(r => r.Score).SequenceEqual(new[] { 20f, 30f }) &&
        passes == 5 && reads == 15, "Mutable input changes later enumeration, earlier scalar materializations remain");
Console.WriteLine($"changed-source: old={Rows(copies)}; replay={Rows(afterMutation)}; passes={passes}; reads={reads}");

static string Rows(IEnumerable<Row> rows) => Pairs(rows.Select(r => (r.Id, r.Score)));
static string Pairs(IEnumerable<(int Id, float Score)> rows) =>
    string.Join(",", rows.Select(r => FormattableString.Invariant($"{r.Id}:{r.Score}")));
static void Require(bool good, string description)
{
    if (!good) throw new InvalidOperationException(description);
}

public sealed class Row
{
    public int Id { get; set; }
    public float Score { get; set; }
}
