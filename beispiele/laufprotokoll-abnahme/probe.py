"""Synthetische Abnahme: ausgeführte Lesevorgänge und bestätigte Zielwirkung getrennt zählen."""
from dataclasses import asdict, dataclass, replace
from contextlib import closing
from pathlib import Path
import json
import sqlite3
import tempfile


@dataclass
class Befund:
    quellen_geprueft: int = 0
    quellfehler: int = 0
    erkannt: int = 0
    vorhandene: int = 0
    uebernommen: int = 0
    ungeklaert: int = 0


def lesen(pfad, schluessel):
    with closing(sqlite3.connect(pfad)) as db:
        zeile = db.execute(
            "SELECT ursprung FROM quittungen WHERE schluessel = ?", (schluessel,)
        ).fetchone()
        return zeile[0] if zeile else None


def speichern(pfad, schluessel, lauf, antwortverlust):
    with closing(sqlite3.connect(pfad)) as db, db:
        neu = db.execute(
            "INSERT INTO quittungen VALUES (?, ?) ON CONFLICT(schluessel) DO NOTHING",
            (schluessel, lauf),
        ).rowcount == 1
    # Injektion hinter dem erfolgreichen Commit, nicht vor dem Schreiben.
    if antwortverlust:
        raise TimeoutError("synthetischer Antwortverlust nach Commit")
    return neu


def erfassen(pfad, lauf, quellen, antwortverlust=None):
    bericht, gesehen = Befund(), set()
    for kandidaten in quellen:
        if kandidaten is None:  # Quelle nicht erreichbar; kein leeres Suchergebnis.
            bericht.quellfehler += 1
            continue
        bericht.quellen_geprueft += 1
        for schluessel in kandidaten:
            gesehen.add(schluessel)
    bericht.erkannt = len(gesehen)
    offen = set()
    for schluessel in sorted(gesehen):
        if lesen(pfad, schluessel) is not None:
            bericht.vorhandene += 1
            continue
        try:
            if speichern(pfad, schluessel, lauf, schluessel == antwortverlust):
                bericht.uebernommen += 1
            else:
                bericht.vorhandene += 1
        except TimeoutError:
            offen.add(schluessel)
    bericht.ungeklaert = len(offen)
    return bericht, offen


def abgleichen(pfad, lauf, bericht, offen):
    rest = {schluessel for schluessel in offen if lesen(pfad, schluessel) != lauf}
    bestaetigt = len(offen) - len(rest)
    return replace(bericht, uebernommen=bericht.uebernommen + bestaetigt,
                   ungeklaert=len(rest)), rest


def pruefe(ist, soll):
    if ist != soll:
        raise AssertionError(f"Soll {soll!r}, Ist {ist!r}")


def main():
    beleg = {}
    with tempfile.TemporaryDirectory() as ordner:
        pfad = Path(ordner) / "probe.sqlite"
        with closing(sqlite3.connect(pfad)) as db, db:
            db.execute("CREATE TABLE quittungen (schluessel TEXT PRIMARY KEY NOT NULL, ursprung TEXT NOT NULL)")
            db.executemany("INSERT INTO quittungen VALUES (?, ?)", [("a", "vorlauf"), ("b", "vorlauf")])

        bericht, offen = erfassen(pfad, "lauf-1", [("a", "b"), ("b", "c"), None])
        pruefe((bericht, offen), (Befund(2, 1, 3, 2, 1, 0), set()))
        beleg["teilweise_erreichbar"] = asdict(bericht)

        wiederholt, offen = erfassen(pfad, "lauf-2", [("c", "c")])
        pruefe((wiederholt, offen), (Befund(1, 0, 1, 1, 0, 0), set()))
        pruefe(lesen(pfad, "c"), "lauf-1")
        beleg["doppelzustellung"] = asdict(wiederholt)

        verloren, offen = erfassen(pfad, "lauf-3", [("d",)], antwortverlust="d")
        pruefe((verloren, offen), (Befund(1, 0, 1, 0, 0, 1), {"d"}))
        beleg["antwort_verloren"] = asdict(verloren)

        # Kein zweites Schreiben: neuer Lesezugriff prüft Schlüssel und Ursprung.
        pruefe(abgleichen(pfad, "fremder-lauf", verloren, offen), (verloren, offen))
        bestaetigt, rest = abgleichen(pfad, "lauf-3", verloren, offen)
        pruefe((bestaetigt, rest), (Befund(1, 0, 1, 0, 1, 0), set()))
        pruefe(abgleichen(pfad, "lauf-3", bestaetigt, rest), (bestaetigt, rest))
        beleg["nach_readback"] = asdict(bestaetigt)
        with closing(sqlite3.connect(pfad)) as db:
            pruefe(db.execute("SELECT COUNT(*) FROM quittungen").fetchone()[0], 4)

        # Der Bericht des fehlgeschlagenen Quellenlaufs ist nicht der einer leeren Quelle.
        nur_fehler, _ = erfassen(pfad, "lauf-4", [None])
        leer, _ = erfassen(pfad, "lauf-5", [()])
        pruefe(nur_fehler, Befund(0, 1))
        pruefe(leer, Befund(1, 0))
        beleg["quelle_ausgefallen"] = asdict(nur_fehler)
        beleg["quelle_erreichbar_und_leer"] = asdict(leer)

    print(json.dumps(beleg, indent=2, sort_keys=True))
    print("OK: 6 belegte Zustandsbilder")


if __name__ == "__main__":
    main()
