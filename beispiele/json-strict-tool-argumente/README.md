# Strikte JSON-Bindung für Werkzeugargumente

Konsolenprobe ohne NuGet-Pakete, Modell, Netzwerkaufruf oder Tool-Effekt. Gemessen am 09.12.2026 unter Linux x86_64 mit .NET SDK 10.0.404.

```bash
dotnet --version
dotnet run -c Release
dotnet run -c Release --no-build
```

Beide Ausführungen ergaben **9/9**. Die Matrix in `Program.cs` prüft Bindung und ID-Format getrennt: einmal gültig, sechsmal Bindungsfehler, zweimal korrekt gebundener, aber fachlich falscher String. Formatprüfung erfolgt hier bewusst separat am DTO und bildet nur die getestete ASCII-ID-Regel ab. Autorisierung und Existenzprüfung sind nicht Bestandteil der Probe.
