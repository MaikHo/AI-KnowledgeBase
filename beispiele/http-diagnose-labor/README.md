# HTTP-Diagnoselabor

Im Repository starten, mit Python 3.12 und ohne Zusatzpakete:

```bash
python3 beispiele/http-diagnose-labor/server.py
```

Der Server lauscht nur auf `127.0.0.1:18779`. `--port 0` wählt einen freien
Port und druckt die tatsächliche URL. Beenden mit Strg+C. Das Labor enthält
kein Modell, keine echten Tokens, keinen Upstream und kein TLS. Es gibt
weder Antwortzeiten eines LLMs noch echte Tokenzahlen aus.

```bash
base=http://127.0.0.1:18779
curl -fsS "$base/health"
curl -fsS "$base/echo" -H 'Content-Type: application/json' \
  -H 'Authorization: Bearer demo-only' -d '{"message":"test"}'
curl -i "$base/echo" -H 'Content-Type: application/json' -d '{}'
curl -fsSN "$base/api/chat" -H 'Content-Type: application/json' \
  -H 'Authorization: Bearer demo-only' -d '{"stream":true}'
curl -fsSN "$base/v1/chat/completions" -H 'Content-Type: application/json' \
  -H 'Authorization: Bearer demo-only' -d '{"stream":true}'
```

Erwartet: GET und gültiger POST liefern 200, der POST ohne Labortoken 401.
NDJSON hat je Zeile ein JSON-Objekt und endet hier mit `done: true`. Beim
SSE-Beispiel trennt eine Leerzeile die Ereignisse. Es enthält Text, ein
Abschlussereignis, eine künstliche Usage-Angabe und `[DONE]`. Diese Form
dient als Testsignal, nicht als universeller Anbieter-Vertrag.

[Bedienung der drei Werkzeuge](../../wissen/http/einstieg.md)
