# OpenAI-SDK-Retry-Gegenprobe (Python und C#)

Die beiden **echten** SDKs verwenden ausschließlich einen künstlichen HTTP-Transport. Kein Socket wird geöffnet; die URL `127.0.0.1:1/v1` dient als geprüfter Platzhalter. Die Zeichenfolge `fixture-not-a-credential` ist kein Schlüssel. Keine Modell-, Provider- oder Tool-Ausführung. Die Fixture zählt POSTs, prüft Modell/Pfad/Nachricht und dieselben Bytes innerhalb jedes Falls. Sechs Fälle mit Sollausgabe separat je SDK. Kein Test tatsächlicher Wartezeit, externer Effekte oder serverseitiger Idempotenz.

Voraussetzungen: Python 3.12.16, .NET SDK 10.0.404 (Runtime 10.0.15). Python-Paketstände in requirements.txt; NuGet-Paketgraph mit Lockfile. Setup benötigt Paketquellen, die Probe selbst keine Netzwerkverbindung.

Aus dem Repository-Stamm:

```sh
python3 -m venv .venv-retry
.venv-retry/bin/python -m pip install -r beispiele/openai-sdk-retry/requirements.txt
.venv-retry/bin/python beispiele/openai-sdk-retry/probe.py
dotnet restore beispiele/openai-sdk-retry/csharp --locked-mode
dotnet run --project beispiele/openai-sdk-retry/csharp --no-restore -c Release
```

Unter Windows den Python-Interpreter unter `.venv-retry/Scripts/python.exe` verwenden. Beide Programme prüfen ihre erwarteten Requestzahlen und Statuswerte. Ein Fehler oder eine Abweichung führt zu einem fehlgeschlagenen Lauf. Vergleich: expected-python.txt / expected-dotnet.txt.

Quellen und die Grenzen der Abnahme: [Lokaler Chat-Adapter: Retry-Probe](../../wissen/dotnet/openai-dotnet-lokaler-chat-adapter.md#praxisprobe-ein-sdk-aufruf-kann-mehrere-post-versuche-auslösen).
