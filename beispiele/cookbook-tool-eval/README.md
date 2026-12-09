# Tool-Eval: Python und C# mit derselben JSON-Fixture

Neun synthetische Fälle; kein Modell, Netzwerkdienst oder Anbieter-SDK. [Fachartikel](../../wissen/agentic/openai-cookbook-tool-eval-python-und-csharp.md).

Im Beispielordner mit Python 3.12 und .NET 10 ausführen:

```sh
python3 grade.py > python.txt
mkdir -p empty-feed
DOTNET_CLI_TELEMETRY_OPTOUT=1 dotnet restore ToolEval.csproj --source "$PWD/empty-feed" -p:NuGetAudit=false
DOTNET_CLI_TELEMETRY_OPTOUT=1 dotnet build ToolEval.csproj --no-restore -c Release
dotnet bin/Release/net10.0/ToolEval.dll cases.json > csharp.txt
cmp python.txt csharp.txt
```

Der leere Feed und deaktivierte NuGet-Audit gelten ausschließlich für dieses paketfreie Fixture. Referenz: 9 Zeilen, SHA-256 `9af4471f2816504f7c0fbe6c4f6bb0da4aa884a3231a2261e06bed215323b68a`. Die Felder in `out` sind Trefferzahl, Nenner und hartes Gate. `0/0 true` steht für erwartete Untätigkeit, nicht für einen Quotienten.
