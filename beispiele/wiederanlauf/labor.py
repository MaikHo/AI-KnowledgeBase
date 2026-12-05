"""Simuliert Commit im Ziel, verlorene Antwort und Neustart eines Workers."""
from contextlib import closing
import os
from pathlib import Path
import sqlite3
import subprocess
import sys
import tempfile
import unittest

OPERATION = "csv-bericht:auftrag-1:revision-1"
EXIT_NACH_COMMIT = 73


def vorbereiten(ordner, idempotent):
    with closing(sqlite3.connect(ordner / "aufgaben.sqlite")) as db, db:
        db.execute("""CREATE TABLE task (id INTEGER PRIMARY KEY, stand TEXT,
                      worker TEXT, generation INTEGER, bis INTEGER)""")
        db.execute("INSERT INTO task VALUES (1, 'pending', NULL, 0, 0)")
    with closing(sqlite3.connect(ordner / "ziel.sqlite")) as db, db:
        regel = " UNIQUE" if idempotent else ""
        db.execute("CREATE TABLE effekt (id INTEGER PRIMARY KEY, operation TEXT" +
                   regel + ", wert TEXT NOT NULL)")


def reservieren(ordner, worker, jetzt, dauer=10):
    with closing(sqlite3.connect(ordner / "aufgaben.sqlite")) as db, db:
        zeile = db.execute("""UPDATE task SET stand = 'running', worker = ?,
                              generation = generation + 1, bis = ?
                              WHERE id = 1 AND (stand = 'pending' OR
                                (stand = 'running' AND bis <= ?))
                              RETURNING generation""",
                           (worker, jetzt + dauer, jetzt)).fetchone()
        return zeile[0] if zeile else None


def abschliessen(ordner, worker, generation, jetzt):
    with closing(sqlite3.connect(ordner / "aufgaben.sqlite")) as db, db:
        cursor = db.execute("""UPDATE task SET stand = 'succeeded' WHERE id = 1
                               AND stand = 'running' AND worker = ?
                               AND generation = ? AND bis > ?""",
                            (worker, generation, jetzt))
        return cursor.rowcount == 1


def ziel_verbuchen(ordner, idempotent, wert="synthetischer CSV-Bericht"):
    with closing(sqlite3.connect(ordner / "ziel.sqlite")) as db, db:
        if idempotent:
            db.execute("""INSERT INTO effekt (operation, wert) VALUES (?, ?)
                          ON CONFLICT(operation) DO NOTHING""", (OPERATION, wert))
            zeile = db.execute("SELECT id, wert FROM effekt WHERE operation = ?",
                               (OPERATION,)).fetchone()
            if zeile[1] != wert:
                raise ValueError("Dieselbe Operations-ID bezeichnet andere Nutzdaten")
            return zeile[0]
        return db.execute("INSERT INTO effekt (operation, wert) VALUES (?, ?)",
                          (OPERATION, wert)).lastrowid


class Wiederanlauf(unittest.TestCase):
    def szenario(self, idempotent, anzahl):
        with tempfile.TemporaryDirectory() as tmp:
            ordner = Path(tmp)
            vorbereiten(ordner, idempotent)
            worker_a = subprocess.run([sys.executable, __file__, "--absturz",
                                      tmp, str(int(idempotent))], check=False, timeout=15)
            self.assertEqual(worker_a.returncode, EXIT_NACH_COMMIT)
            with closing(sqlite3.connect(ordner / "ziel.sqlite")) as db:
                self.assertEqual(db.execute("SELECT COUNT(*) FROM effekt").fetchone()[0], 1)
            self.assertIsNone(reservieren(ordner, "B", 9))
            self.assertEqual(reservieren(ordner, "B", 10), 2)
            self.assertFalse(abschliessen(ordner, "A", 1, 11))
            self.assertEqual(ziel_verbuchen(ordner, idempotent), anzahl)
            self.assertTrue(abschliessen(ordner, "B", 2, 11))
            self.assertFalse(abschliessen(ordner, "B", 2, 11))
            with closing(sqlite3.connect(ordner / "ziel.sqlite")) as db:
                self.assertEqual(db.execute("SELECT COUNT(*) FROM effekt").fetchone()[0], anzahl)

    def test_blinder_retry_dupliziert_wirkung(self):
        self.szenario(False, 2)

    def test_stabile_id_verhindert_doppelte_wirkung(self):
        self.szenario(True, 1)

    def test_gleiche_id_mit_abweichendem_inhalt_ist_konflikt(self):
        with tempfile.TemporaryDirectory() as tmp:
            ordner = Path(tmp)
            vorbereiten(ordner, True)
            ziel_verbuchen(ordner, True)
            with self.assertRaises(ValueError):
                ziel_verbuchen(ordner, True, "anderes Ergebnis")


if __name__ == "__main__":
    if len(sys.argv) == 4 and sys.argv[1] == "--absturz":
        ordner = Path(sys.argv[2])
        if reservieren(ordner, "A", 0) != 1:
            raise RuntimeError("Erstreservierung fehlt")
        ziel_verbuchen(ordner, sys.argv[3] == "1")
        os._exit(EXIT_NACH_COMMIT)  # Kein lokaler Abschluss nach Ziel-Commit.
    unittest.main(verbosity=2)
