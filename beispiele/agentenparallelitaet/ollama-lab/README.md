# Realmodellprobe: Zeit bis zur Qualitätsgrenze und kurzer paralleler Chat

Die Probe ist rein synthetisch und bewusst klein. Sie benutzt die native lokale Ollama-Chat-API ohne Werkzeuge, RAG, Cloud oder externe Daten. Keine Aussagen über die Leistungsfähigkeit eines bestimmten produktiven Servers ableiten. Die JSON-Datei dokumentiert den tatsächlichen Lauf am 26.12.2026, einschließlich aller Antworten und serverseitig gemeldeter Laufzeit-/Tokenfelder. Der Warm-up ist separat enthalten.

## Voraussetzungen und Wiederholung

- Isolierter Linux-x64-Rechner; hier 9 logische CPUs, 9,7 GiB RAM, 100 % CPU-Modelllauf, kein Swap. Mindestens ausreichend Speicher für Gewichte und Runner, nicht auf einem produktiven Modellserver ausprobieren.
- Ollama [v0.40.25](https://github.com/ollama/ollama/releases/tag/v0.40.25) mit `ollama-linux-amd64.tar.zst` SHA-256 `48dae470e2cf4a5d42d36dcf8a9364facef4bd277bf2a7a5e7518a9991d4ef99`. Nur CPU-Laufzeitdateien aus dem archivierten Release verwendet.
- [Qwen2.5 14B Instruct Q3_K_M](https://ollama.com/library/qwen2.5:14b-instruct-q3_K_M) (Gewicht 7.339.204.448 Byte, SHA-256 `ab276aaec8a716b37167d63977c10db5e29807e6a2a8b9ebfa3ba8bb20602796`, Manifest-ID `4d8dbee0507f…`). Modell-Lizenzlayer Apache-2.0; Gewichte sind nicht Teil dieses Repos. Beispielcode und synthetische Fixtures unter der Repo-Lizenz. Kein automatischer Download durch die Probe.
- Python 3 (Standardbibliothek). Modell muss bereits in einem separat eingerichteten, privaten Ollama-Modellordner vorhanden sein. Nicht die Konfiguration eines bestehenden Servers verändern.

Auf einem isolierten Prüfserver den lokal bereitgestellten Modellprozess mit folgenden Einstellungen starten (Loopback-Adresse und freier Port müssen stimmen):

```bash
OLLAMA_HOST=127.0.0.1:11445 OLLAMA_NO_CLOUD=1 \
OLLAMA_NUM_PARALLEL=2 OLLAMA_MAX_LOADED_MODELS=1 \
OLLAMA_CONTEXT_LENGTH=1024 OLLAMA_MAX_QUEUE=8 \
OLLAMA_KEEP_ALIVE=10m ollama serve
```

Der reale Runner bestätigte zwei Slots à 1024 Tokens und Start mit `--host 127.0.0.1 --offline`; die CPU-Ausgabe von `ollama ps` zeigte 100 % CPU. Eine OS-weite Netzsperre wurde nicht geprüft. Der Python-Client adressiert ausschließlich `127.0.0.1:11445`, deaktiviert Proxys und startet keinen Server. Versions-/Gewichtsbindung vor der Wiederholung selbst prüfen.

```bash
python probe.py             # echte Inferenz; erzeugt report.json im aktuellen Ordner
python verify_report.py report.json  # nur Offline-Validierung einer vollständigen Messung
python verify_report.py                # die mitgelieferte historische Evidenz prüfen
```

Erfolg: 8/8 vergleichbare Versuche mit jeweils zwei korrekten Arbeitsergebnissen plus korrektem Kurzchat; insgesamt 24/24 Antworten, ein separater Warm-up. Der echte Wiederholungslauf kann andere Laufzeiten oder Fehler liefern; `probe.py` speichert jede abgeschlossene Gruppe einschließlich nie erfüllter Qualitätsgrenze und Fehlern. Die Validierung bricht ab, wenn der konkrete vollständige Evidenzvertrag nicht erfüllt ist. Keine Wiederholungen im Benchmark; ein späterer echter Retry wäre als zusätzliche Anfrage/Tokenlast zu erfassen. Der Testcode misst Übermittlung bis zum ersten empfangenen nichtleeren Antwortfragment, nicht sichtbare Chatoberfläche, und Fertigstellung bis geprüftem JSON-Endergebnis. Beide Provider-Tokenzähler werden für alle drei Anfragen pro Gruppe summiert; keine tatsächlichen Kosten oder Cache-Arbeit abgeleitet. Cache nicht zwischen Versuchen geleert, Reihenfolge beim zweiten Fixture umgekehrt. Der abhängige Schritt B wird in beiden Varianten erst nach validierter Antwort A gestartet. Kein produktiver Agent, keine Werkzeuge, keine Abrufe, keine 64k-Kontexte oder GPU-Systeme getestet.
