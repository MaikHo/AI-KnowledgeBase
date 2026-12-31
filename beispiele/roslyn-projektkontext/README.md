# Roslyn-Probe: gleiche Quellbytes, anderer Projektkontext

Voraussetzung für die exakt nachgewiesene Ausgabe: .NET SDK 10.0.404, Runtime 10.0.15 (geprüft Linux x64). Das Projekt referenziert die mit diesem SDK gelieferten Compiler-Assemblies über `MSBuildToolsPath`; es enthält keine zusätzliche NuGet-Abhängigkeit, keinen MCP-Server und keine Produktivdaten. Für eigene dauerhaft eingesetzte Werkzeuge sind explizite, projektverträgliche Paketversionen und die Analyse des wirklichen Solution-/Projektstands vorzusehen, nicht dieser SDK-interne Referenzpfad.

Vom Repository-Wurzelverzeichnis:

```sh
dotnet --version
dotnet restore beispiele/roslyn-projektkontext/Probe.csproj --locked-mode
dotnet run --project beispiele/roslyn-projektkontext --no-restore -c Release
```

Erwartet: die drei Profile aus `expected.txt`. Bei Abweichung wirft das Programm eine Exception. Die synthetische Example-Kompilierung wird nur analysiert, weder emittiert noch geladen oder ausgeführt. Die darunterliegenden Compiler-Assemblies werden tatsächlich ausgeführt. Bei anderen SDKs kann insbesondere die ausgewiesene Assembly-Version abweichen.

Die Probe benutzt dieselben Quellbytes mit verschiedenen Präprozessorsymbolen. Der SemanticModel-Befund gilt für genau den erzeugten Syntaxbaum in seiner jeweiligen Compilation. Ein reales MSBuild-Projekt, Analyzer, Source Generator, Workspace, MCP-Transport, native Plattform oder LLM wurde hier nicht geprüft.
