---
title: "Hugging Face Hub: Modellartefakte revisionsfest für lokale Inferenz übernehmen"
kind: guide
updated: 2026-12-09
tags: [hugging-face, ollama, local-llm, provenance, supply-chain]
---

# Hugging Face Hub: Modellartefakte revisionsfest für lokale Inferenz übernehmen

**Leitfrage:** Wie kann ein Team nachweisen, welche Modellgewichte auf einem lokalen Runner liegen, ohne diesem Runner Internetzugriff oder Hub-Zugangsdaten zu geben?

**Kurzantwort:** Den Hub-Client als Beschaffungswerkzeug verwenden, nicht als Inferenzschicht. Abruf und Online-Abgleich laufen in einem getrennten Staging-Bereich. Ein freigegebener Dateisatz mit Hashes und Herkunft geht zur lokalen Runtime. Diese prüft die transferierten Dateien offline und importiert unter einem neuen Kandidatennamen statt den aktiven Stand zu überschreiben.

## Was die Werkzeuge wirklich belegen

| Ebene | Geprüfte Fähigkeit | Grenze |
|---|---|---|
| Hugging Face Hub | `hf download` bzw. `snapshot_download` wählen eine Revision; Dateinamen oder Filter begrenzen den Abruf. `--dry-run` zeigt den Downloadbedarf, ohne Dateien zu beziehen; dabei kann der Hub zur Metadatenauflösung kontaktiert werden. [1–3] | `main` oder ein Tag sind nicht dasselbe wie die volle Commit-ID. Ein gefilterter Download ist kein vollständiger Repository-Snapshot. |
| Integrität | `hf cache verify` vergleicht lokale Dateien mit Hub-Prüfsummen. Der Code von v2.6.0 behandelt fehlende und zusätzliche Dateien standardmäßig als Warnung, nicht als Fehler; abweichende Hashes sind Fehler. [1, 4] | Auch ein passender Hash belegt nicht, wer die Gewichte gebaut oder konvertiert hat. Ein erfolgreicher Dateiabgleich ist keine Lizenz- oder Laufzeitfreigabe. |
| Ollama | Lokale GGUF-Datei über `FROM` im Modelfile einbinden und mit `ollama create` importieren. Auch gesplittetes GGUF ist dokumentiert; GGUF wird beim Import nicht nachquantisiert. [5] | Dateiformat und Hash garantieren weder Architekturunterstützung noch richtige Chat-Templates, Stop-Tokens oder Tool Calls. |
| Provenienz | SLSA trennt Artefakt-Digest, Signatur, Builder-Vertrauen und erwartete Build-Parameter. [6] | Das ist ein Vergleichsmaßstab, keine Aussage, dass ein bestimmtes Hub-Modell eine solche Attestation liefert. Ohne geprüften Nachweis bleibt die Konvertierung als unbestätigt markiert. |

**Stand:** `huggingface_hub` v2.6.0 (04.12.2026), Commit `43e9e10bfd2eab55b6b63620776c4171a20b4f9d`. Der Client steht unter Apache-2.0. Daraus folgen keine Nutzungs- oder Weitergaberechte an Modellgewichten, Tokenizer-Dateien oder Trainingsdaten. Modellkarte und eigentlichen Lizenztext an der konkreten Revision prüfen; bei Community-Quantisierungen das Basismodell und die Rechte am abgeleiteten Artefakt separat erfassen. Zugang zu einem Gated Repository ersetzt diese Prüfung nicht. [1, 7]

## Zwei Abrufmuster, zwei Prüforakel

**Vollständiger Snapshot im Hub-Cache.** Sinnvoll für kleine Repositories oder wenn alle Konfigurationsdateien und Gewichte desselben Checkpoints benötigt werden. Beispielbefehle mit Platzhaltern, nur auf dem Staging-Rechner:

```bash
export HF_HUB_DISABLE_IMPLICIT_TOKEN=1
hf download "$REPO_ID" --revision "$REVISION" --dry-run
hf download "$REPO_ID" --revision "$REVISION"
hf cache verify "$REPO_ID" --revision "$REVISION" \
  --fail-on-missing-files --fail-on-extra-files
```

`REVISION` ist der zuvor geprüfte vollständige Hub-Commit, nicht der Commit des Python-Clients. `HF_HUB_DISABLE_IMPLICIT_TOKEN` ersetzt keine Egress-Sperre; einen benötigten Gated-Zugriff bewusst und nur im Staging konfigurieren. Cache-Snapshots können auf Dateien im Blob-Cache verweisen. Beim Export echte Dateiinhalte übernehmen, nicht bloß den Snapshot-Ordner mit potenziell relativen Links versenden. [2–4, 8]

**Gezielter Dateisatz.** Sinnvoll, wenn ein Repository mehrere Quantisierungen anbietet. Wähle genau eine Quantisierung, alle dazugehörigen Shards und die relevanten Herkunfts-/Lizenznachweise. Führe erst Dry-Run, dann Abruf mit derselben Liste und demselben Commit aus. Prüfe jede tatsächlich übernommene Datei gegen ihre Hub-Metadaten. Beim CLI-Abgleich dürfen fehlende Repo-Dateien hier erwartet sein: `--fail-on-missing-files` wäre das falsche Orakel. Der Abgleich ersetzt aber **nicht** die strikte Vollständigkeit des selbst festgelegten Dateisatzes. Für die Abnahme anhand der eigenen Liste müssen alle erwarteten Dateien vorhanden sein; unbekannte Pfade, fehlende Shards und Hash-Abweichungen schlagen fehl. `--local-dir` erzeugt Hilfsmetadaten unter `.cache/huggingface/`; diese gehören nicht ins Übergabeartefakt. [2–4]

## Praxisentwurf: lokale Übergabe ohne Hub-Zugang des Runners

1. **Staging:** Manifest mit Anbieter, Repository-ID, voller Revision, konkreten relativen Dateinamen, Bytezahl, SHA-256, Basis-/Quantisierungsherkunft und Lizenzentscheid erstellen. Fehlende Herkunft bezeichnen, nicht aus dem Dateinamen ableiten. Kein ausführbares Repository-Material in den Runner übernehmen. Manifest in einem kontrollierten, getrennten Freigabepfad ablegen. Ein Hash neben einer Datei, den derselbe unkontrollierte Transfer austauschen kann, bietet keinen Vertrauensanker.
2. **Offline-Prüfung:** Auf dem Runner den freigegebenen Pfadsatz exakt vergleichen, dann Größen und Hashes prüfen. Negativfälle: ein Byte verändert, ein Shard fehlt, eine unerwartete Datei liegt bei. Alle drei Fälle stoppen vor dem Import. `HF_HUB_OFFLINE=1` betrifft Hub-Zugriffe dieser Bibliothek, nicht sämtliche Netzverbindungen eines Prozesses; für eine belastbare Offline-Grenze die Ausführungsumgebung selbst ohne Egress betreiben. [8]
3. **Runtime-Test:** Die geprüfte GGUF-Datei in einem separaten Kandidaten importieren, etwa mit `Modelfile` und `ollama create`. Runner-Version, Modelfile, lokales Modell und Dateimanifest gemeinsam referenzieren. Mit synthetischen Prompts erfolgreiche Ausgabe, Abbruch, erwartete strukturierte Daten und gegebenenfalls Tool Calls separat prüfen. Erst danach die freigegebene Referenz wechseln; vorherigen Stand als Rückfallversion behalten.

**Nicht dasselbe wie** [Datensatz-Replay](datensatz-revision-und-streaming-replay.md): Dort geht es zusätzlich um die Reihenfolge der gelesenen Stichprobe. Hier steht die bewusste Übernahme konkreter Modellartefakte in eine getrennte Runtime im Mittelpunkt.

**Prüfumfang:** Primärdokumentation und den Quellcode des gebundenen Client-Tags geprüft. Die Befehle und Negativfälle sind ein nachvollziehbarer Prüfplan, keine ausgeführten Modell- oder Runner-Tests.

## Quellen

1. Hugging Face, [Release v2.6.0](https://github.com/huggingface/huggingface_hub/releases/tag/v2.6.0) und [Client-Lizenz am geprüften Commit](https://github.com/huggingface/huggingface_hub/blob/43e9e10bfd2eab55b6b63620776c4171a20b4f9d/LICENSE).
2. Hugging Face, [Download-Schnittstellen](https://huggingface.co/docs/huggingface_hub/en/package_reference/file_download).
3. Hugging Face, [Download-CLI am geprüften Commit](https://github.com/huggingface/huggingface_hub/blob/43e9e10bfd2eab55b6b63620776c4171a20b4f9d/src/huggingface_hub/cli/download.py) und [Snapshot-Abruf am geprüften Commit](https://github.com/huggingface/huggingface_hub/blob/43e9e10bfd2eab55b6b63620776c4171a20b4f9d/src/huggingface_hub/_snapshot_download.py).
4. Hugging Face, [Cache-Layout und Verifikation](https://huggingface.co/docs/huggingface_hub/en/guides/manage-cache) und [CLI-Exitlogik](https://github.com/huggingface/huggingface_hub/blob/43e9e10bfd2eab55b6b63620776c4171a20b4f9d/src/huggingface_hub/cli/cache.py#L811-L916).
5. Ollama, [Importing a Model](https://docs.ollama.com/import#_importing-a-gguf-model).
6. SLSA, [Verifying artifacts, Spezifikation v1.2](https://slsa.dev/spec/v1.2/verifying-artifacts).
7. Hugging Face, [Model Cards](https://huggingface.co/docs/hub/model-cards) und [Gated models](https://huggingface.co/docs/hub/en/models-gated).
8. Hugging Face, [Environment variables](https://huggingface.co/docs/huggingface_hub/en/package_reference/environment_variables).
