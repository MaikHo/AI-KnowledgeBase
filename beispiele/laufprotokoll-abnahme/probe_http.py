"""HTTP-Abnahme für fachliche Wirkung; nur synthetische Daten auf Loopback."""
from contextlib import closing
from http.client import HTTPConnection, RemoteDisconnected
from http.server import BaseHTTPRequestHandler, HTTPServer
from pathlib import Path
from socket import SHUT_WR
from tempfile import TemporaryDirectory
from threading import Thread
import json
import sqlite3

PATH = "/quittungen/"
KEYS = {"normal", "danach", "davor"}


def pruefe(ist, soll):
    if ist != soll:
        raise AssertionError(f"Soll {soll!r}, Ist {ist!r}")


def server_fuer(db_pfad):
    versuche = []

    class Adapter(BaseHTTPRequestHandler):
        def log_message(self, *_):
            pass

        def antwort(self, status, daten):
            ausgabe = json.dumps(daten).encode("utf-8")
            self.send_response(status)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(ausgabe)))
            self.end_headers()
            self.wfile.write(ausgabe)

        def schluessel(self):
            return self.path[len(PATH):] if self.path.startswith(PATH) else ""

        def do_GET(self):
            with closing(sqlite3.connect(db_pfad)) as db:
                row = db.execute("SELECT lauf FROM quittung WHERE schluessel = ?",
                                 (self.schluessel(),)).fetchone()
            self.antwort(200, {"lauf": row[0]}) if row else self.antwort(404, {})

        def do_POST(self):
            key = self.schluessel()
            if key not in KEYS or self.headers.get("Content-Length") != "0":
                self.antwort(400, {})
                return
            lauf = self.headers["X-Probe-Lauf"]
            versuche.append(key)
            if key == "davor":
                self.connection.shutdown(SHUT_WR)
                return
            with closing(sqlite3.connect(db_pfad)) as db, db:
                neu = db.execute("INSERT INTO quittung VALUES (?, ?) ON CONFLICT DO NOTHING",
                                 (key, lauf)).rowcount == 1
            if key == "danach":
                self.connection.shutdown(SHUT_WR)
                return
            self.antwort(201 if neu else 200, {"neu": neu})

    return HTTPServer(("127.0.0.1", 0), Adapter), versuche


def anfrage(port, methode, key, lauf=None):
    with closing(HTTPConnection("127.0.0.1", port, timeout=3)) as c:
        header = {"X-Probe-Lauf": lauf, "Content-Length": "0"} if lauf else {}
        c.request(methode, PATH + key, headers=header)
        res = c.getresponse()
        return res.status, json.loads(res.read())


def schreiben(port, key, lauf):
    try:
        status, daten = anfrage(port, "POST", key, lauf)
    except RemoteDisconnected:
        return "ungeklaert"
    if (status, daten.get("neu")) == (201, True):
        return "uebernommen"
    if (status, daten.get("neu")) == (200, False):
        return "vorhanden"
    raise AssertionError(f"Unerwartete Antwort: {status}")


def abgleichen(port, key, lauf):
    status, antwort = anfrage(port, "GET", key)
    if status == 200 and antwort.get("lauf") == lauf:
        return "uebernommen"
    if status in {200, 404}:
        return "ungeklaert"
    raise AssertionError(f"Unerwartete Rücklesung: {status}")


def main():
    with TemporaryDirectory() as ordner:
        db_pfad = Path(ordner) / "probe.sqlite"
        with closing(sqlite3.connect(db_pfad)) as db, db:
            db.execute("CREATE TABLE quittung (schluessel TEXT PRIMARY KEY, lauf TEXT NOT NULL)")
        server, versuche = server_fuer(db_pfad)
        with server:
            worker = Thread(target=server.serve_forever)
            worker.start()
            port = server.server_port
            try:
                pruefe(schreiben(port, "normal", "lauf-1"), "uebernommen")
                pruefe(schreiben(port, "normal", "lauf-2"), "vorhanden")
                pruefe(abgleichen(port, "normal", "lauf-2"), "ungeklaert")
                pruefe(schreiben(port, "danach", "lauf-3"), "ungeklaert")
                pruefe(schreiben(port, "davor", "lauf-4"), "ungeklaert")
                pruefe(abgleichen(port, "danach", "lauf-9"), "ungeklaert")
                pruefe(abgleichen(port, "danach", "lauf-3"), "uebernommen")
                pruefe(abgleichen(port, "davor", "lauf-4"), "ungeklaert")
                pruefe(versuche, ["normal", "normal", "danach", "davor"])
                with closing(sqlite3.connect(db_pfad)) as db:
                    pruefe(db.execute("SELECT COUNT(*) FROM quittung").fetchone()[0], 2)
            finally:
                server.shutdown()
                worker.join()
    print("OK: 10 Prüfungen; Rücklesung löst keinen weiteren POST aus")


if __name__ == "__main__":
    main()
