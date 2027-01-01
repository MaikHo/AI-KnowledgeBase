# Werkzeugausgabe und abrufbarer Nachweis

Ein kleiner unabhängiger Prüfvertrag für einen Agent-Host: Python 3.12 und .NET 10 ohne externe Pakete, dieselben 11 Fälle, feste synthetische Bytes und ein eigener temporärer Ordner. Der Demo-Inline-Grenzwert beträgt 16 Bytes und ist **kein** OpenCode-Default. Die vertrauenswürdigen Sollbytes ersetzen im Labor ein separat gespeichertes Manifest mit Länge und SHA-256. Der Dateipfad stammt aus dem eigenen Fixture, nicht vom Modell. Die zwei booleschen Zustände Scope/Ablauf sind simuliert, keine echte Autorisierungs- oder Uhrprüfung.

Aus dem Repository-Hauptverzeichnis:

```sh
python3 beispiele/opencode-output-evidence/probe.py
dotnet restore beispiele/opencode-output-evidence/csharp/Probe.csproj --locked-mode
dotnet run --project beispiele/opencode-output-evidence/csharp/Probe.csproj --no-restore -c Release
```

Beide Ausgaben müssen vollständig mit `expected.txt` übereinstimmen. Ein vorher gespeicherter Pfad kann nach dem ersten erfolgreichen Lesezugriff fehlen. Tatsächlicher Schreibfehler an einem Pfad unter einer regulären Datei, fehlende Datei, bewusst geänderte Bytes gleicher Länge und Löschung werden lokal ausgeführt. `reads` zählt den in der Funktion erreichten Dateileseversuch, nicht Systemaufrufe; Scope-/Ablaufablehnung geschieht davor. Die Programme löschen nur ihre selbst angelegten temporären Fixtures.

Kein Nachbau oder Lauf von OpenCode, kein Modell, kein geschützter Pfadauflöser, keine Symlink-/TOCTOU-/Nebenläufigkeits-/Race-, Produktions- oder Tokenmessung. Im realen Host muss der Abruf an einen geprüften aktuellen Zugriff, eine erwartete Revision und eine sichere Ressourcen-ID gebunden sein; die Größe vor bzw. während des Lesens begrenzen. Ein Digest allein beweist weder Herkunft noch fachliche Richtigkeit.
