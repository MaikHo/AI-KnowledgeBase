# Basalt: Listener, API-Key und CORS getrennt prüfen

Die Diagnose verwendet die öffentlichen Mock-Fixtures von [Basalt 0.12.0, Commit 09a63c28966a905ba28752d74fd99a7ce970c961](https://github.com/jesdga95/basalt/tree/09a63c28966a905ba28752d74fd99a7ce970c961). Sie startet zwei synthetische HTTP-Listener ausschließlich auf `127.0.0.1` mit dynamisch gewählten Ports, ohne Modellgewichte, GPU, private Daten oder externe Verbindung. Der lokal erzeugte Fixture-Key ist kein produktiver Schlüssel.

## Reproduktion

Python 3.12 und uv, getrennte lokale Arbeitskopien. `KB` zeigt auf die Wissensbasis. Aus der separaten Basalt-Arbeitskopie:

```sh
git clone --branch v0.12.0 --depth 1 https://github.com/jesdga95/basalt.git
cd basalt
git rev-parse HEAD # 09a63c28966a905ba28752d74fd99a7ce970c961
uv sync --frozen --no-dev --python 3.12
uv run --no-sync python -m unittest -v \
  serve.tests.test_serve_split.ParserAndConfig \
  serve.tests.test_serve_split.SplitListeners \
  serve.tests.test_security.OverHttp.test_with_a_key_the_host_check_is_off \
  serve.tests.test_security.OverHttp.test_curl_and_sdks_without_origin \
  serve.tests.test_security.OverHttp.test_cross_site_page_is_refused \
  serve.tests.test_security.OverHttp.test_with_a_key_the_key_decides
PYTHONPATH=. uv run --no-sync python "$KB/beispiele/basalt-listener-boundary/probe.py"
```

Die eigene Probe stellt 28 lesende Requests (sieben Pfade, zwei Listener, jeweils ohne und mit Fixture-Key) und zwei OPTIONS-Requests. Sie prüft ausschließlich HTTP-Status und Vorhandensein des passenden CORS-Headers; die Originaltests nutzen zusätzlich den CPU-Mock-Chat. Keine tatsächliche Modellantwort oder TLS-/Proxy-/LAN-/Benutzerrollengrenze geprüft. Die Ergebnisse enthalten keine Portnummern oder Schlüssel. Siehe [result.json](result.json) und [dokumentierte Einordnung](../../wissen/lokal/localhost-ist-keine-inferenzgrenze.md#basalt-0120-zwei-listener-sind-keine-zwei-benutzerrollen).
