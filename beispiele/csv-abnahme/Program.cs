using Microsoft.VisualBasic.FileIO;

var cases = new (string Name, string Row, string SecondField)[]
{
    ("Einfach", "42,rot\r\n", "rot"),
    ("Komma im Feld", "42,\"rot, blau\"\r\n", "rot, blau"),
    ("Escaped Quotes", "42,\"er sagt \"\"rot\"\"\"\r\n", "er sagt \"rot\""),
    ("Zeilenumbruch im Feld", "42,\"erste\r\nzweite\"\r\n", "erste\r\nzweite")
};
var simplePassed = 0;
var parserPassed = 0;
foreach (var test in cases)
{
    var simple = test.Row.TrimEnd('\r', '\n').Split(',');
    using var parser = new TextFieldParser(new StringReader(test.Row))
    {
        HasFieldsEnclosedInQuotes = true,
        TrimWhiteSpace = false
    };
    parser.SetDelimiters(",");
    var parsed = parser.ReadFields() ?? [];
    var expected = new[] { "42", test.SecondField };
    var simpleOk = simple.SequenceEqual(expected, StringComparer.Ordinal);
    var parserOk = parsed.SequenceEqual(expected, StringComparer.Ordinal) && parser.EndOfData;
    simplePassed += simpleOk ? 1 : 0;
    parserPassed += parserOk ? 1 : 0;
    Console.WriteLine($"{test.Name,-24} Split: {(simpleOk ? "PASS" : "FAIL")}  Parser: {(parserOk ? "PASS" : "FAIL")}");
}
Console.WriteLine($"Split: {simplePassed}/{cases.Length}; Parser: {parserPassed}/{cases.Length}");
return simplePassed == 1 && parserPassed == cases.Length ? 0 : 1;
