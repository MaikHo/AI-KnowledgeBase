# Ollama-Sampler-Defaults an tatsächlichen Konvertern

Go 1.26.12/Linux x64. Zwei gepinnte öffentliche Quellstände, keine Modellgewichte und kein API-Key. Diese Probe treibt die originalen Request-Konverter für Chat Completions, Text Completions und Responses sowie die native Chat-JSON-Dekodierung. Sie serialisiert die Optionsmap erneut, analog zum nativen Request der Middleware, und führt die tatsächlichen Optionsfunktionen in der Reihenfolge Default, GenerationDefaults, Modelloptionen, Request aus. Die Werte 0,4/0,6 und 0,25/0,5 sind reine Testwerte, keine Angaben zu einem echten Modell. Bei Responses wird zusätzlich `ToResponse` mit einer kontrollierten Antwort direkt aufgerufen.

Vom Stamm der geklonten KnowledgeBase aus mit einem eigenen Wegwerfverzeichnis:

~~~sh
probe="$PWD/beispiele/ollama-sampler-defaults"
work=$(mktemp -d)
for profile in old new; do
  case "$profile" in
    old) version=0.34.4; sha=b2da9e468af2479058ae18c6d908ed29de410684;;
    new) version=0.40.26; sha=e26e8ad74e547a85e3c723c7410cee2ffe87cedf;;
  esac
  git clone --depth=1 --branch "v$version" https://github.com/ollama/ollama.git "$work/$profile"
  test "$(git -C "$work/$profile" rev-parse HEAD)" = "$sha" || exit 1
  cp "$probe/sampler_defaults_test.go" "$work/$profile/openai/knowledgebase_sampler_defaults_test.go"
  (cd "$work/$profile" && KB_OLLAMA_VERSION="$version" CGO_ENABLED=0 GOTOOLCHAIN=local \
      go test -mod=readonly ./openai -run '^TestKnowledgeBaseSamplerDefaults$' -count=1 -v) > "$work/$profile.log" || exit 1
  grep 'converted=' "$work/$profile.log" > "$work/$profile.txt"
  diff -u "$probe/expected-$profile.txt" "$work/$profile.txt" || exit 1
done
~~~

Vier Endpunkte mal vier Eingabeprofile, 16/16 je Version. Zwei abschließende Kandidatenläufe pro Version bytegleich; SHA-256 der 16 Ergebniszeilen:

- 0.34.4: `bf0e1681475f7c7fa7908c7388eb11569406c399503ef9f9bd09098f5e8f34d1`.
- 0.40.26: `5e985e17a35a968fd5c643b7e5f6a925e65c33489e6a30855e496454e7d2ab19`.

`present=false` bedeutet, dass der konvertierte Optionsschlüssel nicht vorhanden ist, nicht lediglich, dass sein gedruckter Abfragewert null ist. `echo` ist der direkte Response-Konverter, nicht das tatsächliche Ergebnis eines Runner-Samplers. Der ursprüngliche Server- und Middlewarecode wurde gelesen, jedoch nicht aufgerufen. Kein echter HTTP-/Modell-/SDK-Test und keine Aussage über zulässige Parameterwerte in der Inferenz-Engine.

[Fachartikel](../../wissen/lokal/ollama-sampling-und-modellparameter.md#praxisprobe-fehlender-sampler-parameter-ist-nicht-automatisch-ein-default).
