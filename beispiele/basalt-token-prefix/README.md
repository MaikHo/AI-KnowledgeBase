# Basalt: Token-Prefix-Cache ist keine KV-Messung

Kleine eigene CPU-Diagnose am offiziellen Basalt-Release [v0.12.0, Commit 09a63c28966a905ba28752d74fd99a7ce970c961](https://github.com/jesdga95/basalt/tree/09a63c28966a905ba28752d74fd99a7ce970c961). Die Probe ruft die Python-Service-Funktion des Originals mit dessen öffentlich verfügbaren Test-Fixtures auf. Sie baut weder die C++/CUDA-Engine noch lädt sie ein Modell oder ein Bild. Die Zeichenanzahl zählt Aufrufe des künstlichen ByteTokenizers, nicht verarbeitete GPU-Tokens, Netzwerkbytes oder Laufzeit.

## Reproduktion

Voraussetzungen: Python 3.12 und uv, getrennte temporäre Verzeichnisse, freier Speicher für die im Original gelockten Python-Abhängigkeiten. Die eigene Probe in einer lokalen Kopie der Wissensbasis behalten; `KB` auf deren absoluten Pfad setzen. Aus einer separaten Arbeitskopie des **öffentlichen** Basalt-Repositorys:

```sh
git clone --branch v0.12.0 --depth 1 https://github.com/jesdga95/basalt.git
cd basalt
git rev-parse HEAD # 09a63c28966a905ba28752d74fd99a7ce970c961
uv sync --frozen --no-dev --python 3.12
uv run --no-sync python -m unittest -v serve.tests.test_service_prompt_prefix_routing serve.tests.test_prompt_prefix_cache serve.tests.test_prompt_prefix_equivalence
PYTHONPATH=. uv run --no-sync python "$KB/beispiele/basalt-token-prefix/probe.py"
```

Der zweite Befehl für Tests benötigt kein live laufendes Backend; er startet ausschließlich Original-Unit-Tests. Der eigene Prüfsatz prüft sechs Schritte mit Assertions. Die [aufgezeichnete Resultatdatei](result.json) zeigt die tatsächliche, zweimal bytegleiche Ausgabe. Die Original-Unit-Tests liefen zweimal 17/17 mit Python 3.12.16 auf Linux x64; die Quellblobs für die untersuchten Stellen und das uv.lock wurden mit dem Release abgeglichen. Der künstliche Eingabetext, Modellstub und der Bild-Platzhalter sind keine produktiven Daten.

Nach dem Clear werden Zählerstände nicht zurückgesetzt: es handelt sich um kumulative CPU-Cache-Hits und -Misses. `gpu_kv_reuse: null` ist absichtlich unbekannt, nicht null wiederverwendete Tokens. Keine Zeit- oder GPU-Messung, keine Behauptung über Qwen-, Ollama- oder LM-Studio-Leistung. Es gibt keine eigene C#-Engine-Variante dieser spezifischen Python-Interna.

Zur [Einordnung der Cache- und Messgrenzen](../../wissen/dotnet/lokale-inferenz-prefill-und-kv-cache.md).
