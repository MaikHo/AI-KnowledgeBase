// Deterministisches Vertragsmodell; kein Anbieteraufruf und keine echte Datenbank.
function modell() {
  const belege = new Map();
  const wirkungen = [];
  const fenster = 10;
  return {
    senden(t, key, payload) {
      const beleg = belege.get(key);
      if (beleg && t < beleg.bis) {
        if (beleg.payload !== payload) throw new Error("NUTZDATENKONFLIKT");
        return beleg.id;
      }
      const id = wirkungen.push(payload);
      belege.set(key, {payload, id, bis: t + fenster});
      return id;
    },
    anzahl: () => wirkungen.length,
  };
}

function gleich(ist, soll, name) {
  if (JSON.stringify(ist) !== JSON.stringify(soll)) {
    throw new Error(name + ": " + JSON.stringify(ist));
  }
  console.log(name);
}

function erneut(ziel, t, auftrag) {
  if (t >= auftrag.retryBis) return "WIRKUNG_UNKLAR";
  return ziel.senden(t, auftrag.key, auftrag.payload);
}

const p = { key: "bericht-17", payload: "synthetischer Bericht", retryBis: 10 };
const ziel1 = modell();
ziel1.senden(0, p.key, p.payload); // Die Antwort kommt nicht beim Sender an.
gleich([erneut(ziel1, 9, p), ziel1.anzahl()], [1, 1], "Vor Frist: vorhandenes Ergebnis");

const ziel2 = modell();
ziel2.senden(0, p.key, p.payload);
gleich([erneut(ziel2, 10, p), ziel2.anzahl()], ["WIRKUNG_UNKLAR", 1],
       "An der Grenze: keine erneute Zustellung");

const ziel3 = modell();
ziel3.senden(0, p.key, p.payload);
gleich([ziel3.senden(10, p.key, p.payload), ziel3.anzahl()], [2, 2],
       "Ohne Fristpruefung: gleiche ID, doppelte Wirkung");

const ziel4 = modell(); // Hier erreichte der urspruengliche Aufruf das Ziel nie.
gleich([erneut(ziel4, 10, p), ziel4.anzahl()], ["WIRKUNG_UNKLAR", 0],
       "Ohne Beleg: auch keine Wirkung ist mit dem Wartezustand vereinbar");
