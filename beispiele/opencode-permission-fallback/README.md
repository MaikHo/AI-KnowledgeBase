# Synthetisches Orakel: Regelreihenfolge und gespeicherte Freigaben

Zwei kleine Eigenimplementierungen lesen denselben Prüfsatz mit acht
Fällen. Sie modellieren ausschließlich die belegte Reihenfolge von
Agent-/Session-Regeln, Fallback bei `ask`, die ausdrücklich benannte
`artifact_publish`-Freigabe und die Ressourcenaggregation.
Nur exakte Zeichenketten und das vollständige Wildcard `*` werden
unterstützt. Kein vollständiger OpenCode-Matcher, keine Pfade, keine
Tools, keine Hooks, keine Managed Policy, keine persistente Datenbank.
Es wird nichts ausgeführt oder genehmigt; keine reale Autorisierung.

Vom Repo-Stamm:
```sh
python3 beispiele/opencode-permission-fallback/probe.py
dotnet run -c Release --project beispiele/opencode-permission-fallback/csharp -- beispiele/opencode-permission-fallback/cases.json
```
Beide Varianten müssen dieselben acht Entscheidungen ausgeben.
