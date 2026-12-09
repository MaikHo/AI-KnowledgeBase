# RAG-Publikationsgrenze · Loopback

[Prüfergebnis](../../wissen/rag/widerruf-und-http-auslieferungsgrenze.md). Die Beispiele untersuchen defensive Freigabeverträge ausschließlich für künstliche Marker, ohne echte Identitäten, Datenbank oder Modelldienst.

```sh
export DOTNET_CLI_TELEMETRY_OPTOUT=1
mkdir -p empty-feed
dotnet restore PublicationProbe.csproj --source "$PWD/empty-feed" -p:NuGetAudit=false
dotnet build PublicationProbe.csproj --no-restore -c Release
dotnet bin/Release/net10.0/PublicationProbe.dll > csharp.txt
python3 probe.py > python.txt
cmp csharp.txt python.txt
cat csharp.txt
```

Drei vollständige, erfolgreiche Wiederholungen am 09.12.2026, .NET SDK 10.0.404/Python 3.12.16. Der leere Feed und der deaktivierte Audit sind nur für dieses paketfreie Kestrel-Fixture gedacht. Beide HTTP-Server binden ausschließlich an Loopback.
