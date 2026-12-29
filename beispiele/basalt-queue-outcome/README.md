# Basalt: Warteschlange und Ergebnisgrenze getrennt beobachten

Ziel: Aufnahme-/Wartefehler von der fachlichen Fertigstellung einer Anfrage trennen. Die identischen synthetischen Fälle in C# und Python verwenden **bereits normalisierte** Ereignisse, keine rohen HTTP- oder SSE-Frames. `terminal` bedeutet ein vom protokollspezifischen Parser bereits nachgewiesenes erfolgreiches Abschlussereignis, nicht ein bloßes `[DONE]`. `doneMarker` ist nur eine zusätzliche, bewusst nicht zur Erfolgsentscheidung genutzte Beobachtung. `eventError` meldet ein Fehlerereignis; ein solcher Fehler überschreibt auch HTTP 200. `effectPossible` ist ein vorgelagerter Nachweis, dass eine externe Wirkung nicht ausgeschlossen werden kann. Ein generischer 503 belegt keinen bestimmten Queue-Grund. Auch `protocol-complete` bedeutet keine fachliche Abnahme oder Tool-Freigabe. Die Funktionen starten niemals eine Wiederholung oder ein Tool.

## Eigener Prüfsatz

Im Repository-Hauptverzeichnis, Python 3.12 und .NET 10 ohne externe Bibliotheken:

```sh
python3 beispiele/basalt-queue-outcome/probe.py
dotnet run --project beispiele/basalt-queue-outcome/csharp -c Release -- beispiele/basalt-queue-outcome/cases.json
```

Erwartet: gleichlautende Ausgaben für 10 Fälle, zuletzt `10/10`. Voll, Timeout, SSE-Fehler trotz HTTP 200, allgemeines Overload ohne präzisen Grund, generischer 503, Heartbeat ohne Abschluss, bestätigter Protokollabschluss, bloßer `[DONE]` und möglicherweise eingetretene Wirkung werden getrennt. Dies ist ein Beispielvertrag, kein allgemeingültiger Provider-Parser; insbesondere hängt die genaue HTTP-Fehlerbehandlung vom gepinnten Provider ab.

## Tatsächlich ausgeführte Originaltests (separat)

Am Original-Commit [09a63c28966a905ba28752d74fd99a7ce970c961](https://github.com/jesdga95/basalt/tree/09a63c28966a905ba28752d74fd99a7ce970c961) (v0.12.0) wurden die Python-Originaltests in einem isolierten, mit `uv.lock` gesperrten Projekt ausgeführt. Voraussetzung ist ein vollständiger lokaler Checkout des öffentlichen Original-Repositories, einschließlich `data/flags.toml`; zunächst fehlte diese Datei im reduzierten Archiv, der Import brach deshalb ab. Aus dem Original-Commit ergänzt, anschließend erfolgreich.

```sh
# Im separaten Basalt-Checkout des exakten Commits, Python 3.12, uv:
uv sync --frozen --no-dev --python 3.12
uv run --no-sync python -m unittest -v serve.tests.test_slot_queue_limits
uv run --no-sync python -m unittest -v serve.tests.test_slot_queue_limits serve.tests.test_queue_keepalive
```

Ergebnis: 10/10 und 16/16, Linux x64/Python 3.12.16; fest gepinnte Python-Abhängigkeiten. Echte HTTP-Aufrufe auf `127.0.0.1` mit dynamischem Port und Mock-Engine (kein GPU-Prozess, keine Modellgewichte), simulierte Uhr für Wartegrenzen. Zwei Testsätze sind kein Durchsatz- oder Latenzbenchmark. Kein fremder Testcode übernommen; öffentliches Original bleibt separat. Basalt-Code MIT, Modell- und Paketlizenzen unabhängig. Kein Server für echte Daten, keine Daten eines Unternehmens, kein Netzwerkzugriff außerhalb des Test-Loopbacks durch die Testaufrufe. Die vorherige Paketinstallation aus dem Lockfile ist davon getrennt.
