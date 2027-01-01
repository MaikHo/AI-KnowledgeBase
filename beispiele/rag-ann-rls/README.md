# Gefilterte Vektorsuche: RLS und HNSW getrennt prüfen

Ein bewusst kleiner Versuch in einer neuen lokalen PGlite/WASM-Datenbank im Arbeitsspeicher. Kein Datenbankdienst, keine Zugangsdaten, keine externen Modelldienste. Paketinstallation benötigt einmal Zugriff auf die npm-Registry oder bereits befüllten Cache; das Labor verwendet keinen Netzwerkdienst.

```sh
npm ci --ignore-scripts --no-audit --no-fund
node lab.mjs
```

Lockdatei enthält genaue Versionen und Integritätswerte. Die beiden npm-Pakete deklarieren Apache-2.0; das ist nicht die Lizenzangabe für jeden Bestandteil der WASM-Distribution. [PGlite dokumentiert die Einbindung der separat ausgelieferten pgvector-Erweiterung](https://pglite.dev/extensions/).

`messung.json` ist ein aufgezeichneter Beleg. In drei lokalen Durchläufen war SHA-256 `99780f25b56d7d68eea29ac149c09415e89d6e7e8a0bb0724216c5b7f115de4c`. Bytegleichheit ist keine allgemeine Anforderung an HNSW auf anderen Versionen oder Plattformen. Das Skript verlangt richtige Pläne, vollständige exakte Referenzen, null fremde IDs sowie eine sichtbare und anschließend zurückgerollte Negativkontrolle. Recall und Unterfüllung werden gemeldet statt eine bestimmte Näherungsqualität für alle Versionen zu erzwingen.

Die absichtlich deaktivierte RLS-Negativkontrolle wird ausschließlich in der eigenen Wegwerf-Datenbank ausgeführt. Sie gehört nicht auf einen fremden oder produktiven Server. [Einordnung und Zahlen](../../wissen/rag/lokale-embeddings.md#praxisprobe-rls-schützt-zeilen-aber-nicht-den-ann-recall).

## Cosine Distance und Float32-Grenzen

Zusätzliche, separate Wegwerf-Datenbank ohne Tabelle, Index, Netzwerk oder Modell. Acht gemeinsame synthetische Vektorpaare in `norm-cases.json`, pgvector 0.8.7/WASM mit den **bestehenden** gelockten Paketen und unabhängiger C#/Python-Referenz (Double nach Float32-Eingabekonvertierung). Das Programm prüft ermittelte Normklasse, rohe SQL-Distanz und SQL-Distanz nach Normalisierung. Die Referenzen prüfen definierte Werte mit absoluter Toleranz 1e-12 und weisen den Nullvektor als nicht definiert aus.

```sh
npm ci --ignore-scripts --no-audit --no-fund
node norm-probe.mjs
python3 norm-reference.py
dotnet restore norm-reference-dotnet --locked-mode
dotnet run --project norm-reference-dotnet --no-restore -c Release -- norm-cases.json
```

Erwartete Ausgaben: `norm-sql-expected.txt` (SQL), `norm-reference-expected.txt` (beide mathematischen Referenzen). Ausgeführt mit Node 24.24.0, Python 3.12.16 und .NET SDK 10.0.404 / Runtime 10.0.15 auf Linux x64; SQL-Ausgabe SHA256 `8b1faa59b79b04ce06db00c5d35a05d97ecee804c2c3b02ad0bdae09ac381fa7`, Referenzausgabe `4629516bb1cc3e43283d11f8935a43c6d3102bf4cca87adf6c00d6c97b21a497`. [Einordnung und konkrete Grenzen](../../wissen/rag/lokale-embeddings.md#praxisprobe-ein-endlicher-float32-vektor-garantiert-keine-brauchbare-cosine-distance).
