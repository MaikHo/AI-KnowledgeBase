# Synthetisches Import-Gate für Embeddings

Vom Wurzelverzeichnis:

```bash
python3 beispiele/ollama-embedding-import/probe.py -v
```

Die neun Tests prüfen eine bewusst strenge Host-Politik für einen lokalen, nativen Ollama-Textimport. Das Programm implementiert **nicht** Ollama oder dessen Tokenizer. Die synthetische Antwort hat zwei künstliche 2D-Vektoren; es prüft Route, ausdrückliche Kürzungsentscheidung, Status, Anzahl, Dimension und endliche Nicht-Null-Vektoren. Die letzte Gegenprobe zeigt rechnerisch, dass unterschiedliche Tokenverteilungen dieselbe Summe haben können. Ein erfolgreiches Gate belegt nicht Modellrevision, tatsächliche Tokenisierung, Vektorqualität, Herkunft oder atomare Indexpublikation. Kein Modell, kein Provider-Netzaufruf und keine Datenbank werden ausgeführt. Siehe [Versionsbefund](../../wissen/rag/lokale-embeddings.md#ollama-v04026-strikte-eingabe-ist-endpunktspezifisch).
