# Widerruf über zwei Gateway-Prozesse

[Versuch und Befunde](../../wissen/rag/widerruf-mehrere-gateways-und-proxy.md). Die Policy und der kontrollierte Puffer liegen im Testtreiber; die zwei Gateways werden als **separate Child-Prozesse** pro Durchlauf auf dynamischen Loopback-Ports gestartet. `cache` ist absichtlich das unsichere Gegenbeispiel, kein empfohlenes Profil.

```sh
export DOTNET_CLI_TELEMETRY_OPTOUT=1
mkdir -p empty-feed
dotnet restore GatewayProbe.csproj --source "$PWD/empty-feed" -p:NuGetAudit=false
dotnet build GatewayProbe.csproj --no-restore -c Release
python3 probe.py --mode python > python.txt
python3 probe.py --mode csharp --dll bin/Release/net10.0/GatewayProbe.dll > csharp.txt
cmp python.txt csharp.txt
cat csharp.txt
```

Der leere Feed und der deaktivierte Audit gelten nur für das paketfreie Beispiel. Keine Schlüssel oder externen Dienste. Referenzausgabe: sechs Zeilen, SHA-256 `a0ee7e02d97e248f6cda5842631128c3c45f349dfdcd5295e76bf09f6967528d`. Mehr Details und bewusste Grenzen stehen im Artikel.
