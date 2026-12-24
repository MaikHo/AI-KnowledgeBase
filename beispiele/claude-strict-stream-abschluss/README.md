# Strikte Tool-Aufrufe: Blockende ist nicht Turn-Ende

Synthetische, gemeinsame C#- und Python-Testfälle aus `cases.json`. Die minimalen Event-Projektionen modellieren nur die für das Beispiel benötigten Client-Tool-Blöcke und Abschlüsse; kein SSE-Parser, kein Claude SDK, keine vollständige API oder allgemeine Schema-Validierung. Ein lokal vorgegebenes Beispiel-Tool `read_status` akzeptiert ausschließlich `{ "id": "T-1" }`. Beide Programme geben nur freigegebene **Kandidaten** aus, keine Tool-Ausführung. `observedServerEffects` ist eine unabhängige künstliche Beobachtung des Testfalls, kein Feld der Claude API und kein Beweis über reale Serverwirkungen. Die frühe Vergleichsregel ist bewusst falsch und wird nur als Zähler ausgeführt.

Im Ordner mit .NET SDK 10 und Python 3 (Standardbibliothek) ausführen:

```bash
dotnet run --project Probe.csproj -c Release
python3 probe.py
```

Beide Ausgaben müssen identisch sein und `12/12 OK` melden. Keine Netzwerk-/Modell-/Toolausführung; kein Nachweis echter Provider-, Budget- oder Sicherheitsgarantien. Der Host braucht nach der Kandidatenzulassung weiterhin unabhängige Fach-, Zugriffs- und Freigabeprüfungen. Nicht blind erneut senden, wenn eine serverseitige Wirkung möglich ist. Originalvertrag: [Strict tool use](https://platform.claude.com/docs/en/agents-and-tools/tool-use/strict-tool-use), [Troubleshooting structured outputs](https://platform.claude.com/docs/en/build-with-claude/structured-outputs/troubleshooting).
