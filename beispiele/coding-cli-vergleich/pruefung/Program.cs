using System;
using CodingCliFixture;

var fail = 0;
var tests = new (string Name, PortRange Range, int Value, bool Expected)[]
{
    ("unterhalb", new PortRange(10, 20), 9, false),
    ("Untergrenze", new PortRange(10, 20), 10, true),
    ("innen", new PortRange(10, 20), 15, true),
    ("Obergrenze", new PortRange(10, 20), 20, true),
    ("oberhalb", new PortRange(10, 20), 21, false),
    ("Einzelwert", new PortRange(10, 10), 10, true),
};
foreach (var (name, range, value, expected) in tests)
{
    var actual = range.Contains(value);
    if (actual == expected)
    {
        Console.WriteLine($"PASS {name}");
    }
    else
    {
        Console.WriteLine($"FAIL {name}: erwartet={expected}, tatsächlich={actual}");
        fail++;
    }
}
Console.WriteLine($"{tests.Length - fail}/{tests.Length} bestanden.");
return fail == 0 ? 0 : 1;
