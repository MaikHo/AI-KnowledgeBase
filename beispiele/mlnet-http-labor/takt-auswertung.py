"""Client-Endzustand und Server-Endzustand pro Soll-ID abgleichen."""
import argparse
from collections import Counter
import json
from math import ceil
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("client", type=Path)
parser.add_argument("server", type=Path)
parser.add_argument("--anzahl", type=int, choices=[1, 40], default=40)
args = parser.parse_args()
client = [json.loads(l) for l in args.client.read_text().splitlines() if l.strip()]
server = [json.loads(l) for l in args.server.read_text().splitlines() if l.startswith("{")]
# Die Serverdatei beginnt mit der Adresse; optionaler Warm-up mit ID 100.
server = [x for x in server if x["id"] != 100]
if [x["id"] for x in client] != list(range(1, args.anzahl + 1)):
    raise ValueError("Client-Soll-IDs unvollständig oder doppelt")
s = {x["id"]: x["stand"] for x in server}
if len(s) != len(server) or not set(s) <= set(range(1, args.anzahl + 1)):
    raise ValueError("Server-IDs doppelt oder außerhalb des Versuchs")
for x in client:
    z = x["stand"]
    terminal = s.get(x["id"])
    if z == "gueltig" and terminal != "berechnet":
        raise ValueError("Antwort ohne passenden Berechnungsbeleg")
    if z == "abgewiesen" and terminal != "abgewiesen":
        raise ValueError("HTTP-Abweisung ohne passenden Serverbeleg")
    if z == "nicht-gestartet" and terminal is not None:
        raise ValueError("Nicht gestartete Client-ID auf dem Server")
    if z not in {"gueltig", "abgewiesen", "nicht-gestartet", "client-timeout"}:
        raise ValueError("Ungültiger Lauf")
valid = [x for x in client if x["stand"] == "gueltig"]

def perzentil(key, p):
    werte = sorted(x[key] for x in valid)
    return werte[ceil(p * len(werte)) - 1] if werte else None

print(json.dumps({
    "client": dict(Counter(x["stand"] for x in client)),
    "server": dict(Counter(s.values())),
    "timeout_serverzustand": [(x["id"], s.get(x["id"], "kein-beleg"))
                              for x in client if x["stand"] == "client-timeout"],
    "nur_gueltige_antworten": len(valid),
    "p50_client_ms": perzentil("clientMs", .5),
    "p95_client_ms": perzentil("clientMs", .95),
    "p95_soll_bis_body_ms": (sorted(x["startverzugMs"] + x["clientMs"] for x in valid)[ceil(.95 * len(valid)) - 1] if valid else None),
    "p99_client_ms": perzentil("clientMs", .99),
    "max_client_ms": perzentil("clientMs", 1),
    "p95_queue_ms": perzentil("bisWorkerMs", .95),
    "p95_predict_ms": perzentil("predictMs", .95),
    "max_pause_ms": perzentil("pauseMs", 1)
}, sort_keys=True))
