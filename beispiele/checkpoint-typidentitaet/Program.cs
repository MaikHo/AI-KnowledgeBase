using System.Reflection;
using System.Text.Json;
using Microsoft.Agents.AI.Workflows.Checkpointing;

var type = typeof(ReviewState);
var real = type.Assembly.GetName();
var bumped = new AssemblyName(real.FullName) { Version = new Version(100, 0, 0, 0) };
var other = new AssemblyName(real.FullName) { Name = "OtherAssembly" };
var cases = new (string Name, TypeId Id, bool Expected)[]
{
    ("exact", new TypeId(type), true),
    ("version-only", new TypeId(bumped.FullName, type.FullName!), args.Single() == "1.29.0"),
    ("other-assembly", new TypeId(other.FullName, type.FullName!), false),
    ("other-type", new TypeId(real.FullName, typeof(AnotherState).FullName!), false)
};
foreach (var entry in cases)
{
    var loaded = JsonSerializer.Deserialize<TypeId>(JsonSerializer.Serialize(entry.Id))
        ?? throw new InvalidOperationException("TypeId roundtrip");
    var actual = loaded.IsMatch(type);
    Console.WriteLine($"{entry.Name}: {actual}");
    if (actual != entry.Expected)
        throw new InvalidOperationException(entry.Name);
}
sealed record ReviewState(int DecisionNumber);
sealed record AnotherState(int DecisionNumber);
