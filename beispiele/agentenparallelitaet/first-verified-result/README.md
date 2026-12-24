# Erstes fertiges Ergebnis ist nicht erstes abgenommenes Ergebnis

Reproduzierbare synthetische C#- und Python-Probe. Gleiche feste Qualitätsgrenze 80, kein Modell und kein Netzwerk. Fehler, erfolgreiche aber fachlich abgelehnte Antwort, akzeptierte Antwort, verspätete Geschwisterwirkung sowie zuerst abgebrochener Kandidat werden durch Futures/Events in genau dieser Reihenfolge freigegeben.

```bash
dotnet run --project Probe.csproj -c Release
python3 probe.py
```

Ohne Python-Optimierung ausführen, da die Prüfungen `assert` verwenden. Beide Programme müssen zwei OK-Zeilen ausgeben. Die Probe belegt API- und Ablaufgrenzen, nicht die Qualität realer Modelle, die Wartezeit eines Chats oder einen gemessenen Geschwindigkeitsvorteil. Der noch laufende Worker wird im Beispiel absichtlich freigegeben und vollständig beobachtet. In einem realen Host muss nach Erreichen einer Abnahmegrenze eine separate Abbruch- und Drain-Policy für noch aktive Geschwister gelten.
