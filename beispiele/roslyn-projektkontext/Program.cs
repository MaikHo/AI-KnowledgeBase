using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Reflection;

// Same input bytes in all profiles; only the compiler configuration changes.
const string source = """
    class Example
    {
        static int Read(int value) => value;
        static int Read(string value) => value.Length;
        static int Run()
        {
    #if MISSING
            return Unknown.Read(1);
    #elif TEXT
            return Read("x");
    #else
            return Read(1);
    #endif
        }
    }
    """;

Console.WriteLine("Roslyn=" + typeof(CSharpCompilation).Assembly
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion);
foreach (var (name, defines, expectedType, expectedError) in new[]
{
    ("integer", Array.Empty<string>(), "System.Int32", ""),
    ("text", new[] { "TEXT" }, "System.String", ""),
    ("missing", new[] { "MISSING" }, "", "CS0103")
})
{
    var options = new CSharpParseOptions(languageVersion: LanguageVersion.CSharp14,
        preprocessorSymbols: defines);
    var tree = CSharpSyntaxTree.ParseText(source, options, path: "Example.cs");
    var compilation = CSharpCompilation.Create("Example", new[] { tree },
        new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    var syntaxErrors = tree.GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error);
    var compilationErrors = string.Join(",", compilation.GetDiagnostics()
        .Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.Id).Order());
    var invocation = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Single();
    var semantic = compilation.GetSemanticModel(tree);
    var symbol = semantic.GetSymbolInfo(invocation).Symbol as IMethodSymbol;
    var type = symbol?.Parameters.Single().Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
        ?? "";
    // FullyQualifiedFormat uses language aliases for special types in this version.
    var normalized = symbol?.Parameters.Single().Type.SpecialType switch
    {
        SpecialType.System_Int32 => "System.Int32",
        SpecialType.System_String => "System.String",
        _ => ""
    };
    if (syntaxErrors != 0 || compilationErrors != expectedError || normalized != expectedType)
        throw new InvalidOperationException($"Unexpected profile {name}: {syntaxErrors}, {compilationErrors}, {type}");
    Console.WriteLine($"{name}: syntaxErrors={syntaxErrors}; compilerErrors={compilationErrors}; boundParameter={normalized}");
}
