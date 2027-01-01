# Native Ollama-Abschlussfelder vor Modellbindung prüfen

Diese Probe benutzt künstliche **einzelne native ChatResponse-Objekte**. Sie testet
die tatsächliche Python-SDK-Deserialisierung, nicht Ollama-Server oder Modell.
Der C#-Teil ist ein separater DOM-Parser ohne SDK/HTTP. Beide verwenden dieselben
20 Roh-JSON-Fixtures in [cases.json](cases.json), einschließlich absichtlich
doppelter Schlüssel in verschiedenen Schreibweisen.

## Reproduktion

Getestet mit CPython 3.12.16, Ollama-Python 0.6.5, HTTPX 0.29.0, Pydantic 2.14.4
und .NET SDK 10.0.404 / Runtime 10.0.15 (Linux x64).

```bash
cd beispiele/ollama-terminal-wire
python3 -m venv .venv
.venv/bin/python -m pip install -r requirements.txt
.venv/bin/python probe.py
dotnet restore Probe.csproj --locked-mode
dotnet run --project Probe.csproj --no-restore -c Release
```

Der Paketinstallationsschritt benötigt Paketregister-Zugriff. Für die Python-Probe
wird die Standardinstanz beim Import des SDK nicht für Requests benutzt; falls
ein gesetzter SOCKS-Proxy ohne Python-SOCKS-Unterstützung bereits beim Import
scheitert, nur für **diesen isolierten Mock-Prozess** die Proxy-Umgebungsvariablen
weglassen. Die angefragte Adresse ist ausdrücklich `mock.invalid`; HTTPX
`MockTransport` beantwortet jede Anfrage selbst, `trust_env=False`.
Unter Windows lautet der Python-Startpfad entsprechend
`.venv\Scripts\python.exe`. C# benötigt keine zusätzlichen NuGet-Pakete.

Die Prüfsätze müssen exakt [expected-python.txt](expected-python.txt) bzw.
[expected-csharp.txt](expected-csharp.txt) liefern; bei Abweichung abbrechen.
`Candidate` bedeutet hier nur, dass die vereinfachte Abschlussklassifizierung
einen Kandidaten zur **weiteren** Prüfung freigeben würde. Es gibt keine echte
Werkzeugausführung, keine Nutzerdaten und keine Speicherung eines Auftrags.
`Incomplete` bei `done:false` bedeutet für die einzelne Fixture nicht terminal;
in einem realen Stream kann danach ein weiterer Frame folgen. Die Rohprüfer
testen ausschließlich die dargestellten Abschluss-/Fehlerfelder und doppelte
Schlüssel, keine vollständige ChatResponse-Schema- oder UTF-8/NDJSON-Framing-
Validierung, keine Byte-/Zeitbudgets und kein tatsächliches HTTP.

## Befund

Bei `done:"true"`, `done:1` oder `done:"yes"` liefert das permissive Python-SDK
in beiden Antwortmodi ein typisiertes True. Ein doppeltes Feld mit letztem Wert
true bzw. stop kann ebenfalls einen Kandidaten erzeugen. Das DOM mit
`AllowDuplicateProperties=true` prüft zwar den booleschen JSON-Typ, verwendet
aber bei `TryGetProperty` den letzten gleichnamigen Wert. Der bewusst strikte
Rohpfad lehnt alle diese Mehrdeutigkeiten ab. Ein HTTP-200-Objekt mit sowohl
`error:"synthetic"` als auch gültig wirkendem Terminal wird im SDK-Stream
als Fehler erkannt, im Batch dagegen als Kandidat klassifiziert. Ein leerer
error-String wird in beiden SDK-Pfaden toleriert. Der Rohprüfer verwirft
jedes vorhandene error-Feld vorsorglich: das ist **unsere** Fail-Closed-Regel,
kein allgemeiner Providervertrag. Die fehlerhaften Fixtures sind keine
belegten Serverantworten.

[Einordnung und Originalquellen](../../wissen/lokal/ollama-streaming-abschluss-und-abbruch.md#praxisprobe-ein-sdk-boolean-ist-kein-rohfeldnachweis).
