---
title: "Wiederanlauf: Der Worker stürzt nach dem Ziel-Commit ab"
kind: guide
updated: 2026-12-09
tags: [checkpoint, idempotenz, sqlite, python, agentic]
description: "Ein Crash-Labor zeigt, warum ein offener Task nicht beweist, dass seine externe Wirkung fehlt."
---

# Wiederanlauf: Der Worker stürzt nach dem Ziel-Commit ab

Der Auftrag steht noch auf „läuft“. Der Bericht ist im Ziel aber schon gespeichert. Wenn der nächste Worker nur auf den Auftragsstatus schaut und blind wiederholt, kann er einen zweiten Bericht erzeugen.

## Direkt ausprobieren

Mit Git und Python 3.12. Keine Zusatzpakete, kein Modellserver, keine echten Dokumente:

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase
python3 beispiele/wiederanlauf/labor.py
```

Der [Test](../../beispiele/wiederanlauf/labor.py) legt zwei temporäre SQLite-Dateien an: eine für den Auftrag und eine für das simulierte Ziel. Worker A läuft als Unterprozess. Er speichert die Wirkung im Ziel und endet dann mit Exitcode 73, ohne den Auftrag abzuschließen. Der übergeordnete Testprozess liest das Ziel über eine neue Verbindung und übernimmt anschließend die Rolle von Worker B. Eine synthetische Uhr bestimmt, wann B übernehmen darf; es gibt keine Wartezeit von zehn realen Sekunden.

| Fall | Was der Test tatsächlich nachweist |
| --- | --- |
| B wiederholt ohne Deduplizierung im Ziel. | Im Ziel stehen danach zwei Einträge. Dieser Test ist trotzdem grün: Er soll den Fehler gerade sichtbar machen. |
| A und B verwenden dieselbe Operations-ID, die im Ziel eindeutig ist, und dieselben Nutzdaten. | B erhält die vorhandene Ergebnis-ID; im Ziel bleibt genau ein Eintrag. |
| Dieselbe Operations-ID steht beim zweiten Aufruf für andere Nutzdaten. | Das Ziel meldet einen Konflikt, statt das alte Ergebnis stillschweigend zurückzugeben. |

Auch geprüft: B bekommt die Reservierung nicht vor Ablauf der Lease. Nach dem Wechsel darf A den Task mit seiner alten Generation nicht mehr abschließen. B kann den Task einmal abschließen; ein zweiter Abschluss ändert nichts.

**Erneut ausgeführt am 09.12.2026:** Linux, Python 3.12.16, SQLite 3.53.1, drei Tests bestanden. Das ist ein Prozessabbruch nach einem SQLite-Commit. Kein Stromausfall, kein Netzwerkfehler und kein Nachweis für ein echtes Fremdsystem.

## Was der nächste Worker tun sollte

1. **Auftragsstatus lesen.** Ein offener Task zeigt, dass der Abschluss lokal fehlt. Er sagt nichts darüber, was das Ziel schon gespeichert hat.
2. **Wirkung prüfen.** Wenn möglich, den Zielzustand über die Operations-ID oder ein eindeutig zugeordnetes Ergebnis nachlesen. Wenn das Ziel einen belastbaren Idempotenzvertrag bietet, nur mit derselben Operations-ID und denselben Nutzdaten erneut anfragen. Fehlt beides, die Wirkung als unklar markieren, statt blind erneut zu schreiben.
3. **Abschluss mit aktueller Generation speichern.** Die **Lease-Generation** schützt hier den Task-Store vor einem alten Worker. Die **Operations-ID** schützt die Wirkung nur dort, wo das Ziel die Eindeutigkeit tatsächlich durchsetzt. Das sind zwei getrennte Zuständigkeiten.

Die Probe ersetzt keine Datenbankuhr, keine Heartbeats und keine Prüfung gleichzeitiger Claims. Sie zeigt auch nicht, dass die alte Generation automatisch in einem externen Ziel gesperrt wäre. Dafür gibt es die getrennte [Probe zur Lease-Grenze im Ziel](workflow-checkpoints.md#praxisprobe-ein-lease-wechsel-ist-am-ziel-nicht-sofort-wirksam).

Auch ein Ziel mit Deduplizierung kann einen späten Retry erneut ausführen, wenn es die Operations-ID inzwischen gelöscht hat. Die [Probe zur Retry-Frist bei begrenzter Deduplizierung](retry-frist-und-idempotenz.md) zeigt den Grenzfall und den sicheren Wartezustand.

## Quellen

- [SQLite: UPSERT und Eindeutigkeitsbedingungen](https://sqlite.org/lang_upsert.html) und [SQLite: Transaktionen](https://www.sqlite.org/lang_transaction.html), geprüft am 09.12.2026.
- [Technisches Handbuch, Kapitel 7.6: Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) als Grundlagenreferenz. Die Probe oben ist ein eigener Test, kein Lauf des Handbuchbeispiels.
