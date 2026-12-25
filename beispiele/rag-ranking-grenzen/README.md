# RRF: Abdeckung, Ähnlichkeitsgrenze und ungültige Einträge

Synthetische, eigenständige Rechenprobe, keine Vektordatenbank oder FTS-Implementierung. Die beiden Programme erhalten dieselbe vorgegebene lexikalische Rangliste, fünf Dokumente, die Query (1, 0), dieselben Relevanzlabels und dieselbe feste Revision. Es wird kein Embedding erzeugt, kein Netz angesprochen und kein Dokumentinhalt gelesen.

## Ausführen

Voraussetzungen: Python 3.12 oder .NET 10 SDK. Keine Drittanbieterpakete.

```bash
python3 beispiele/rag-ranking-grenzen/probe.py
dotnet run --project beispiele/rag-ranking-grenzen/Probe.csproj -c Release
```

Jeder Lauf prüft sechs Ranglisten mit getrennten Zählern und zwei ungültige Cutoffs. Bei einer Abweichung endet das Programm mit Fehlerstatus. Ausgeführt am 25.12.2026 unter Linux x86_64 mit CPython 3.12.16, .NET SDK 10.0.404 und Runtime 10.0.15; zwei Läufe pro Sprache mit identischer Ausgabe (SHA-256 `773b00cb2d1207f60452f75670507648ca32f276d612f56098ec35c0ce21fc85`).

| ID | Vektor | Lexikalischer Rang | Relevanz |
| --- | --- | --- | --- |
| A | (4,1) | 2 | ja |
| B | (3,2) | – | ja |
| C | (1,8) | 1 | nein |
| D | fehlt | – | ja |
| E | (1,3) | – | nein |

Die Relevanz ist vorab als A/B/D definiert und stammt nicht aus den Vektoren. Die Cosine Similarity der vorhandenen gültigen Vektoren beträgt ungefähr 0,970 (A), 0,832 (B), 0,124 (C), 0,316 (E). RRF benutzt je Rangliste 1/(60+Rang), Rang ab 1, Gleichstand per ID. Die Probe wertet alle ausgegebenen IDs aus (höchstens 5); kein Modell-Recall oder Latenzbenchmark. In diesem Beispiel führt ein als ungültig erkanntes Snapshot-Element konservativ zum Verwerfen des semantischen Beitrags; das ist eine ausdrücklich gewählte Fehlerpolitik, kein RRF-Standard. Ein fehlender Vektor bedeutet keine vollständige Abdeckung. Die Kennung „Revision 2“ ist nur eine Testvorgabe, kein Autorisierungsnachweis.

[Erklärung und Primärquellen](../../wissen/rag/lokale-embeddings.md#praxisprobe-ähnlichkeitsgrenze-ist-kein-vollständigkeitsnachweis)
