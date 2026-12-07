# Gefilterte Vektorsuche: RLS und HNSW getrennt prüfen

Ein bewusst kleiner Versuch in einer neuen lokalen PGlite/WASM-Datenbank im Arbeitsspeicher. Kein Datenbankdienst, keine Zugangsdaten, keine externen Modelldienste. Paketinstallation benötigt einmal Zugriff auf die npm-Registry oder bereits befüllten Cache; das Labor verwendet keinen Netzwerkdienst.

```sh
npm ci --ignore-scripts --no-audit --no-fund
node lab.mjs
```

Lockdatei enthält genaue Versionen und Integritätswerte. Die beiden npm-Pakete deklarieren Apache-2.0; das ist nicht die Lizenzangabe für jeden Bestandteil der WASM-Distribution. [PGlite dokumentiert die Einbindung der separat ausgelieferten pgvector-Erweiterung](https://pglite.dev/extensions/).

`messung.json` ist ein aufgezeichneter Beleg. In drei lokalen Durchläufen war SHA-256 `99780f25b56d7d68eea29ac149c09415e89d6e7e8a0bb0724216c5b7f115de4c`. Bytegleichheit ist keine allgemeine Anforderung an HNSW auf anderen Versionen oder Plattformen. Das Skript verlangt richtige Pläne, vollständige exakte Referenzen, null fremde IDs sowie eine sichtbare und anschließend zurückgerollte Negativkontrolle. Recall und Unterfüllung werden gemeldet statt eine bestimmte Näherungsqualität für alle Versionen zu erzwingen.

Die absichtlich deaktivierte RLS-Negativkontrolle wird ausschließlich in der eigenen Wegwerf-Datenbank ausgeführt. Sie gehört nicht auf einen fremden oder produktiven Server. [Einordnung und Zahlen](../../wissen/rag/lokale-embeddings.md#praxisprobe-rls-schützt-zeilen-aber-nicht-den-ann-recall).
