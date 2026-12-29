"""Offener Solltakt gegen ModellTransport.cs (takt oder takt-pause). Nur Loopback."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from hashlib import sha256
from http.client import HTTPConnection, HTTPException
import json
import math
from pathlib import Path
import re
from time import perf_counter_ns, sleep
from urllib.parse import urlsplit

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("url")
parser.add_argument("artefakte", type=Path)
parser.add_argument("cli", type=Path)
parser.add_argument("--takt-ms", type=int, choices=[2, 20], required=True)
parser.add_argument("--erste-timeout-ms", type=int, choices=[20])
parser.add_argument("--anzahl", type=int, choices=[1, 40], default=40)
parser.add_argument("--client-slots", type=int, choices=[1, 4], default=4)
args = parser.parse_args()
url = urlsplit(args.url)
if (url.scheme, url.hostname, url.path, url.query, url.fragment) != ("http", "127.0.0.1", "", "", "") or not url.port or url.username:
    parser.error("Nur vom Labor ausgegebene Loopback-Adresse http://127.0.0.1:PORT verwenden")

vertrag = json.loads((args.artefakte / "entscheidung.json").read_text())
hashwert = sha256((args.artefakte / "modell.zip").read_bytes()).hexdigest().upper()
if hashwert != vertrag["Sha256"]:
    raise ValueError("Modellvertrag stimmt nicht")
referenz = re.findall(r"Score=([01][.,][0-9]{3}); (kein Prüfhinweis|Prüfhinweis)",
                      args.cli.read_text(encoding="utf-8"))
if len(referenz) != 2:
    raise ValueError("Zwei Referenzeingaben erwartet")

def anfrage(id_, soll):
    start = perf_counter_ns()
    mit_timeout = args.erste_timeout_ms if id_ == 1 else None
    verbindung = HTTPConnection("127.0.0.1", url.port, timeout=(mit_timeout or 5000) / 1000)
    daten = {"id": id_, "startverzugMs": max(0, (start - soll) / 1e6)}
    try:
        verbindung.request("POST", f"/anfrage/{id_}", body=b"")
        antwort = verbindung.getresponse()
        body = antwort.read()
        daten["clientMs"] = (perf_counter_ns() - start) / 1e6
        daten["http"] = antwort.status
        if antwort.status not in (200, 503):
            return {**daten, "stand": "anderer-http-fehler"}
        inhalt = json.loads(body)
        if inhalt["id"] != id_:
            raise ValueError("Falsche Antwort-ID")
        if antwort.status == 503:
            if inhalt["stand"] != "abgewiesen":
                raise ValueError("Keine nachgewiesene Queue-Abweisung")
            return {**daten, "stand": "abgewiesen"}
        score, entscheidung = referenz[(id_ - 1) % 2]
        if (inhalt["modellSha256"] != hashwert or inhalt["schwelle"] != vertrag["Threshold"]
                or abs(inhalt["wahrscheinlichkeit"] - float(score.replace(",", "."))) > 0.000501
                or inhalt["pruefhinweis"] != (entscheidung == "Prüfhinweis")
                or inhalt["pruefhinweis"] != (inhalt["wahrscheinlichkeit"] >= inhalt["schwelle"])):
            raise ValueError("Vorhersage weicht vom Artefakt/CLI-Vertrag ab")
        for key in ("bisPredictMs", "predictMs", "bisWorkerMs", "pauseMs"):
            if not math.isfinite(inhalt[key]) or inhalt[key] < 0:
                raise ValueError("Ungültige Serverdauer")
        return {**daten, **inhalt, "stand": "gueltig"}
    except TimeoutError:
        return {**daten, "stand": "client-timeout", "clientMs": (perf_counter_ns() - start) / 1e6}
    except (OSError, ValueError, KeyError, HTTPException) as fehler:
        return {**daten, "stand": "fehler", "fehler": type(fehler).__name__}
    finally:
        verbindung.close()

# Kein geschlossener Regelkreis: Sollzeiten bleiben unabhängig von Antworten.
# Der erste Termin liegt etwas voraus, die begrenzten Slots werden explizit bilanziert.
ergebnisse = []
offen = set()
with ThreadPoolExecutor(max_workers=args.client_slots) as pool:
    anfang = perf_counter_ns() + 50_000_000
    for id_ in range(1, args.anzahl + 1):
        soll = anfang + (id_ - 1) * args.takt_ms * 1_000_000
        rest = (soll - perf_counter_ns()) / 1e9
        if rest > 0:
            sleep(rest)
        fertig = {f for f in offen if f.done()}
        ergebnisse.extend(f.result() for f in fertig)
        offen -= fertig
        if len(offen) == args.client_slots:
            ergebnisse.append({"id": id_, "stand": "nicht-gestartet"})
        else:
            offen.add(pool.submit(anfrage, id_, soll))
    ergebnisse.extend(f.result() for f in offen)

ergebnisse.sort(key=lambda x: x["id"])
if [x["id"] for x in ergebnisse] != list(range(1, args.anzahl + 1)):
    raise AssertionError("Fehlende oder doppelte Soll-ID")
for zeile in ergebnisse:
    print(json.dumps(zeile, sort_keys=True))
if any(x["stand"] in ("fehler", "anderer-http-fehler") for x in ergebnisse):
    raise SystemExit("Mindestens eine Anfrage verletzt den Vertrag; nicht als gültige Messung werten")
