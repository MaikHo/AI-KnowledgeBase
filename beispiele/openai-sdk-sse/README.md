# OpenAI-SDK-SSE-Abschlussprobe in Python und C#

Die zwei **tatsächlichen SDKs** empfangen dieselben zehn künstlichen SSE-Bodies aus `cases.json`. Python 3.12.16/OpenAI 3.66.0/HTTPX2 2.18.4 und .NET 10.0.15 (SDK 10.0.404)/OpenAI 2.15.0/System.ClientModel 1.16.0. Beide führen je Fall genau einen POST an einen künstlichen Transport aus; der Platzhalter `fixture-not-a-credential` ist kein Schlüssel, kein Socket wird geöffnet. Die Probe erfasst sichtbare Updates, Text, FinishReason und normalen bzw. außergewöhnlichen Iteratorabschluss. Sie prüft nicht HTTP-Framing, TCP-Chunkgrenzen, Abbruch, Datenpersistenz, reale Modellserver oder Tools.

Aus dem Repository-Stamm, nachdem Python und .NET installiert sind:

```sh
python3 -m venv .venv-sse
.venv-sse/bin/python -m pip install -r beispiele/openai-sdk-sse/requirements.txt
.venv-sse/bin/python beispiele/openai-sdk-sse/probe.py
dotnet restore beispiele/openai-sdk-sse/csharp --locked-mode
dotnet run --project beispiele/openai-sdk-sse/csharp --no-restore -c Release -- beispiele/openai-sdk-sse/cases.json
```

Unter Windows verwende `.venv-sse/Scripts/python.exe`. Die Einrichtung benötigt Paketquellen; anschließend ist die Probe selbst netzfrei. Beide Programme gleichen jede Zeile mit ihrem eigenen `expected-*.txt` ab und schlagen bei Abweichung fehl. Die beabsichtigte JsonReaderException in den zwei .NET-Negativfällen ist ein erwartetes Ergebnis; sie ist **kein** erfolgreicher Chatabschluss.

[Artikel, Primärquellen und Abnahmegrenzen](../../wissen/dotnet/openai-dotnet-lokaler-chat-adapter.md#praxisprobe-ein-normal-beendeter-sse-iterator-ist-kein-abschlussnachweis).
