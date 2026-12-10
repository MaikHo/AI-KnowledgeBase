"""Zwei Antworten auf Loopback mit dem CLI-Ergebnis desselben Modells vergleichen."""
import argparse
from hashlib import sha256
import json
from pathlib import Path
import math
import re
from urllib.error import HTTPError
from time import perf_counter_ns
from urllib.parse import urlsplit
from urllib.request import build_opener, HTTPRedirectHandler, ProxyHandler, Request


def pruefe(wahr, meldung):
    if not wahr:
        raise AssertionError(meldung)


parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("url")
parser.add_argument("artefakte", type=Path)
parser.add_argument("cli", type=Path)
args = parser.parse_args()
url = urlsplit(args.url)
if (url.scheme, url.hostname, url.path, url.query, url.fragment) != ("http", "127.0.0.1", "", "", "") or not url.port or url.username:
    parser.error("Nur vom Labor ausgegebene Loopback-Adresse http://127.0.0.1:PORT verwenden")

hashwert = sha256((args.artefakte / "modell.zip").read_bytes()).hexdigest().upper()
vertrag = json.loads((args.artefakte / "entscheidung.json").read_text(encoding="utf-8"))
pruefe(hashwert == vertrag["Sha256"], "Lokale Modell-SHA stimmt nicht")
referenz = re.findall(r"Score=([01][.,][0-9]{3}); (kein Prüfhinweis|Prüfhinweis)", args.cli.read_text(encoding="utf-8"))
pruefe(len(referenz) == 2, "Erwarte beide festen CLI-Eingaben in Reihenfolge")
class KeinRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        raise HTTPError(req.full_url, code, "Weiterleitung im Loopback-Labor verboten", headers, fp)


opener = build_opener(ProxyHandler({}), KeinRedirect())
for id_, (score, entscheidung) in enumerate(referenz, 1):
    req = Request(f"{args.url}/anfrage/{id_}", data=b"", method="POST")
    start = perf_counter_ns()
    with opener.open(req, timeout=5) as response:
        pruefe(response.status == 200, "HTTP 200 erwartet")
        body = response.read()
        client_ms = (perf_counter_ns() - start) / 1e6
    pruefe(bool(body), "Vollständiger JSON-Body erwartet")
    daten = json.loads(body)
    pruefe(daten["id"] == id_ and daten["modellSha256"] == hashwert, "ID oder Modell unterschiedlich")
    pruefe(daten["schwelle"] == vertrag["Threshold"], "Schwelle unterscheidet sich")
    pruefe(abs(daten["wahrscheinlichkeit"] - float(score.replace(",", "."))) <= 0.000501, "Abweichung vom gerundeten CLI-Score")
    pruefe(daten["pruefhinweis"] == (entscheidung == "Prüfhinweis"), "CLI-Entscheidung unterscheidet sich")
    pruefe(daten["pruefhinweis"] == (daten["wahrscheinlichkeit"] >= daten["schwelle"]), "Schwelle falsch ausgewertet")
    pruefe(all(math.isfinite(x) and x >= 0 for x in (client_ms, daten["bisPredictMs"], daten["predictMs"])), "Ungültige Dauern")
    print(json.dumps({**daten, "clientMs": client_ms}, sort_keys=True))
