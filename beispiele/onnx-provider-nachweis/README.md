# CPU-Negativkontrolle für den Execution-Provider-Nachweis

Der Versuch erzeugt ausschließlich einen kleinen synthetischen ONNX-Graphen `Add` → `Mul` (Opset 17, IR 9). Kein Sprachmodell, keine realen Daten, keine GPU, keine Latenzmessung. Python erzeugt das Modell; C# liest exakt dieselbe Datei. Beide Programme prüfen reale Profilereignisse und getrennte Fehlerursachen, statt das bloße Initialisieren einer Session als Ausführungsbeleg zu behandeln.

## Reproduzieren

Geprüft mit Python 3.12, ONNX 1.20.1 und ONNX Runtime 1.32.0 sowie .NET SDK 10.0.404 / `Microsoft.ML.OnnxRuntime` 1.32.0 auf Linux x64. Die Python-Abhängigkeiten sind in `requirements.txt` versioniert, NuGet im Lockfile.

```sh
python3 -m venv .venv
. .venv/bin/activate
python -m pip install --only-binary=:all: -r requirements.txt
python probe.py fixture.onnx
dotnet restore --locked-mode
dotnet run --no-restore -- fixture.onnx
```

Für einen zweiten Lauf einen neuen Dateinamen wählen: `probe.py` überschreibt keine vorhandene Fixture. Profil- und optimierte Modelldateien liegen jeweils in einem neuen temporären Ordner und werden nach Abschluss entfernt. Der Graph soll in beiden Fällen `[6, 6]` liefern; eine Fehlkonfiguration muss den jeweils erwarteten Fehler melden. Beide Programme wählen CPU für echte Inferenz; der fünfte Negativfall registriert bewusst keinen anderen Provider und erwartet Ablehnung bereits beim Sessionstart. In Python wird zusätzlich der Wrapper-Fallback mit `enable_fallback=False` deaktiviert (versionsbezogen). Telemetrie wird vor der Session über das SDK deaktiviert; kein Nachweis betriebssystemweiter Netzisolierung.

## Tatsächlich beobachtet am 24.12.2026

- Ohne Run: 0 `_kernel_time`-Events.
- Original und BASIC-optimierte Datei: je zwei Kernel-Events mit `CPUExecutionProvider`, je `[6, 6]`.
- Expliziter CPU-EP bei deaktiviertem CPU-Fallback: Konfigurationskonflikt.
- Kein expliziter EP bei deaktiviertem CPU-Fallback: Knoten sind dem Default-CPU-EP zugeordnet, Sessionstart abgelehnt.
- Beide Sprachen 5/5, zweimal. Die Fixture hat SHA-256 `10121a2f0968dbb72371fd1e5dee0dab186257b105a1cdf971b514cbec74e0ab`, das jeweilige optimierte Modell `3022e7e5e58810485a646c5c4cf894dd0a7c8615265c6a465dbd6dc2c7a7b06d` in diesem Lauf. Das ist keine Garantie für byteidentische Artefakte auf einer anderen Plattform oder Runtime-Version.

Siehe [Execution Provider nachweisen](../../wissen/dotnet/onnx-runtime-execution-provider-nachweis.md). Echte GPU und Ziel-RIDs, Treiber und Laufzeitkosten bleiben offen.
