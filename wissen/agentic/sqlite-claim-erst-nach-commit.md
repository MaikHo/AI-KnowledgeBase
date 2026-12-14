---
title: "SQLite-Queue: Ein Claim gilt erst nach dem Commit"
kind: guide
updated: 2026-12-14
tags: [sqlite, queue, worker, python, orchestration]
description: "Vier lokale Tests zeigen, wann ein reservierter Auftrag sichtbar wird und warum ein belegter Schreibslot keine leere Queue bedeutet."
---

# SQLite-Queue: Ein Claim gilt erst nach dem Commit

Ein Worker reserviert Auftrag 1. SQLite meldet die ID über `UPDATE … RETURNING`. Darf der Worker jetzt schon anfangen? **Erst wenn der Commit der Reservierung erfolgreich war.** Solange die Transaktion offen ist, kann der Claim noch zurückgerollt werden.

## Direkt ausprobieren

Mit Git und Python 3.12. Keine Zusatzpakete und kein Modellserver:

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase
python3 beispiele/wiederanlauf/test_queue_claim.py -v
```

Der [Test](../../beispiele/wiederanlauf/test_queue_claim.py) legt eine temporäre SQLite-Datei mit zwei Aufträgen an. Zwei unabhängige Verbindungen simulieren Worker A und B. Die Aufrufe sind in einer festen Reihenfolge angeordnet: Transaktionen überlappen, ohne dass Threads oder Wartezeiten das Ergebnis bestimmen.

| Situation | Was der Test beobachtet |
| --- | --- |
| A erhält die ID 1 über `RETURNING`, ohne zu committen. | B liest beide Aufträge als frei. Nach dem Rollback von A kann B Auftrag 1 reservieren. |
| A hält die Schreibtransaktion offen. | B kann lesen, bekommt beim Claim aber `SQLITE_BUSY`, obwohl Auftrag 2 frei ist. |
| A committet den Claim, hat Auftrag 1 aber noch nicht abgeschlossen. | B kann Auftrag 2 reservieren. Die eigentliche Arbeit muss die Schreibsperre nicht halten. |
| A und B machen jeweils zuerst ein `SELECT` und danach ein unbedingtes `UPDATE`. | Beide wählen Auftrag 1. Das zweite Update überschreibt den ersten Besitzer, obwohl beide je eine geänderte Zeile melden. |

**Gegenprobe:** Entferne in einer Kopie des Skripts nur `WHERE owner IS NULL` aus der Unterabfrage in `claim_next`. Jetzt wählt B nach dem Commit von A erneut Auftrag 1. Zwei Tests sollen fehlschlagen. So siehst du, dass sie nicht bloß ein erfolgreiches SQL-Statement prüfen, sondern wem welcher Auftrag gehört.

**Erneut ausgeführt am 09.12.2026:** Linux, Python 3.12.16, SQLite 3.53.1, WAL. Vier Tests bestanden; die Gegenprobe erzeugte die erwarteten zwei Fehler. `timeout=0` macht die Sperre im Labor sofort sichtbar und ist keine Empfehlung für den Betrieb.

## Ein noch offenes Schreibstatement kann den Commit verhindern

Der vorhandene Python-Test liest die `RETURNING`-Zeilen in `claim_next` vollständig mit `fetchall()`. Wer den Claim für einen anderen Treiber nachbaut, muss auch dort das Schreibstatement vor dem Commit beenden. SQLite unterscheidet in seiner Transaktionsdokumentation zwei Fälle: Ein noch offenes `SELECT` verhindert einen expliziten Commit nicht allein. Bei einem noch laufenden Schreibstatement kann der eigene Commit dagegen mit `SQLITE_BUSY` scheitern, auch ohne einen zweiten Worker. Deshalb bei einem fehlgeschlagenen Commit weder Arbeit starten noch automatisch eine andere Verbindung als Ursache annehmen.

[SQLite: explizite Transaktionen und aktive Statements](https://www.sqlite.org/lang_transaction.html#implicit_versus_explicit_transactions) · [SQLite: RETURNING und Änderungen](https://www.sqlite.org/lang_returning.html#acid_changes), Quellenprüfung 14.12.2026. Abgrenzender Testentwurf: ein mehrzeiliges `UPDATE … RETURNING` in einer einzelnen Verbindung starten, nur eine Zeile lesen und den Cursor offen halten. Dann Commit versuchen, das Schreibstatement beenden und den Commit erneut prüfen. Dieser Zusatzfall wurde nicht ausgeführt; die vier bestehenden Versuche betreffen andere Abläufe.

## Was das für deine Queue bedeutet

- **Kurz reservieren, dann arbeiten.** Den Claim in einer kurzen Transaktion abschließen. Erst danach die Inferenz oder einen Tool-Aufruf starten.
- **Sperre und leere Queue getrennt behandeln.** `SQLITE_BUSY` sagt in der Probe, dass der zweite Schreibversuch gerade nicht möglich ist, nicht, dass keine Arbeit vorliegt. Wiederholungen begrenzen und getrennt von fachlichen Auftragsversuchen zählen.
- **Nach dem Start bleibt der Wiederanlauf eine eigene Frage.** Ein gültiger Claim verhindert nicht automatisch doppelte Effekte nach einem Worker-Absturz. Dafür gibt es das [Crash-Labor am separaten Ziel](crash-nach-ziel-commit.md).

Die Probe misst keinen Durchsatz. Sie prüft weder Multi-Host-Betrieb noch Lease-Übernahme oder einen .NET-Provider. Ein [separates Labor in C# und Python](../dotnet/sqlite-wal-checkpoint-und-lesesnapshot.md) zeigt, wie ein lesender Snapshot den WAL-Checkpoint beeinflusst, nicht wie eine Queue Aufträge reserviert.

## Quellen

- SQLite: [RETURNING und Commit](https://www.sqlite.org/lang_returning.html#acid_changes), [Isolation und WAL](https://www.sqlite.org/isolation.html), [Transaktionsmodi](https://www.sqlite.org/lang_transaction.html#deferred_immediate_and_exclusive_transactions), geprüft am 09.12.2026.
- [Checkpoints im technischen Handbuch, Beispielcode](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) als Vergleich: dort sequenzielle Reservierung eines konkreten Tasks; hier Auswahl aus einer Queue bei überlappenden Transaktionen.
