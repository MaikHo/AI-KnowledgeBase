"""Prüft vier synthetische IDs über Loopback; kein Benchmark und kein Modell."""
import argparse
import asyncio
import json
from urllib.parse import urlsplit


def pruefe(wahr, meldung):
    if not wahr:
        raise AssertionError(meldung)


async def anfrage(url, methode, pfad):
    reader, writer = await asyncio.open_connection(url.hostname, url.port)
    writer.write(
        f"{methode} {pfad} HTTP/1.1\r\nHost: {url.netloc}\r\n"
        "Connection: close\r\nContent-Length: 0\r\n\r\n".encode("ascii")
    )
    await writer.drain()
    return reader, writer


async def schliessen(writer):
    writer.close()
    await writer.wait_closed()


async def antwort(reader):
    kopf = await reader.readline()
    pruefe(kopf.startswith(b"HTTP/1.1 "), "HTTP-Antwort erwartet")
    status = int(kopf.split()[1])
    headers = {}
    while True:
        zeile = await reader.readline()
        if zeile in (b"\r\n", b""):
            break
        name, wert = zeile.split(b":", 1)
        headers[name.lower()] = wert.strip().lower()
    if headers.get(b"transfer-encoding") == b"chunked":
        daten = bytearray()
        while groesse := int((await reader.readline()).split(b";", 1)[0].strip(), 16):
            daten.extend(await reader.readexactly(groesse))
            pruefe(await reader.readexactly(2) == b"\r\n", "Chunk-Ende fehlt")
        pruefe(await reader.readline() == b"\r\n", "Chunk-Trailer nicht erwartet")
    elif b"content-length" in headers:
        daten = await reader.readexactly(int(headers[b"content-length"]))
    else:
        daten = await reader.read()
    return status, json.loads(daten) if daten else None


async def prueflauf(url):
    offen = []

    async def sende(methode, pfad):
        reader, writer = await anfrage(url, methode, pfad)
        offen.append(writer)
        return reader, writer

    async def einmal(methode, pfad):
        reader, writer = await sende(methode, pfad)
        try:
            return await antwort(reader)
        finally:
            await schliessen(writer)

    async def beobachte(id_, passt):
        while True:
            status, body = await einmal("GET", f"/stand/{id_}")
            if status == 200 and passt(body):
                return body
            pruefe(status in (200, 404), f"Unerwarteter Status bei ID {id_}")
            # Nur die Abfragefrequenz begrenzen. Fortschritt hängt vom Zustand ab.
            await asyncio.sleep(0.01)

    try:
        pruefe((await einmal("GET", "/ready"))[0] == 200, "Dienst nicht bereit")
        erster, _ = await sende("POST", "/anfrage/1")
        await beobachte(1, lambda x: x["stand"] == "rechnet")

        _, zweiter = await sende("POST", "/anfrage/2")
        await beobachte(2, lambda x: x["stand"] == "wartet")
        pruefe(await einmal("POST", "/anfrage/3") == (503, {"id": 3, "stand": "abgewiesen"}),
               "Volle Queue muss 503 mit ID liefern")

        await schliessen(zweiter)
        await beobachte(2, lambda x: x["abbruchGesehen"] is True)
        pruefe((await einmal("POST", "/freigabe"))[0] == 204, "Freigabe fehlt")
        pruefe(await antwort(erster) == (200, {"id": 1, "stand": "berechnet"}),
               "Erste Antwort fehlt oder ist unvollständig")
        await beobachte(2, lambda x: x["stand"] == "vor-berechnung-abgebrochen")
        pruefe(await einmal("POST", "/anfrage/4") == (200, {"id": 4, "stand": "berechnet"}),
               "Nach dem Auslesen muss Platz frei sein")
        enden = {}
        for id_ in (1, 2, 3, 4):
            status, body = await einmal("GET", f"/stand/{id_}")
            pruefe(status == 200, f"Endstatus zu ID {id_} fehlt")
            enden[id_] = body["stand"]
        pruefe(enden == {1: "berechnet", 2: "vor-berechnung-abgebrochen",
                        3: "abgewiesen", 4: "berechnet"}, "Auftragsbilanz falsch")
        print(json.dumps(enden, sort_keys=True))
    finally:
        await asyncio.gather(*(schliessen(w) for w in offen), return_exceptions=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("url", type=urlsplit)
    url = parser.parse_args().url
    if (url.scheme, url.hostname, url.path, url.query, url.fragment) != ("http", "127.0.0.1", "", "", "") or not url.port:
        parser.error("Nur vom Labor ausgegebene Loopback-Adresse http://127.0.0.1:PORT verwenden")
    asyncio.run(asyncio.wait_for(prueflauf(url), timeout=10))
