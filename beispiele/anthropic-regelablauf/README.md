# Regelzustände im veröffentlichten Pantry-Simulator

Reproduktion **ohne Modell, API-Key, Netzwerkaufruf im Prüfprogramm oder zusätzliche Python-Pakete**. Python 3.12.16; der öffentliche Apache-2.0-Quellstand bleibt getrennt und wird nicht in dieses Repository kopiert. Das Prüfprogramm ist eine eigene synthetische Probe, keine Reproduktion der Agentenstudie.

## Ausführung

Zuerst den unveränderten Quellstand neben die Wissensbasis klonen und dessen Commit verifizieren:

```bash
git clone https://github.com/anthropics/multi-agent-political-economy.git ../multi-agent-political-economy
git -C ../multi-agent-political-economy checkout --detach 29170f74b16c08026b782281bc0ea0f052837132
python3 beispiele/anthropic-regelablauf/probe.py ../multi-agent-political-economy
```

Der Checkout muss sauber und auf dem angegebenen Commit sein. Das Skript ruft ausgewählte Originalmethoden der Welt direkt auf, nicht den Modellharness, nicht externe APIs und nicht die vollständige Turn-/Tool-Budget-Simulation. Die Eingaben sind festgelegte neutrale Beispieltexte. Die JSON-Ausgabe enthält nur Zustands- und Zählerwerte. Erwartet: fünf Fallgruppen, keine AssertionError-Meldung, identische Ausgabe für Wiederholungen mit festem Seed. Die geprüfte Ausgabe ist [expected.json](expected.json).

## Was geprüft wird

- Edit am vierten Arbeitstag ändert die Textrevision, verlängert im Sunset-Profil aber das Ablaufdatum nicht.
- Renew verlängert die Dauer ohne neue Textrevision oder Edit-Log-Zeile. Der Lesenachweis enthält dieselbe ID/Version, obwohl das Ablaufdatum anders angezeigt wird.
- Eine früher gelesene Textkopie bleibt im Prüfspeicher erhalten; ein neues Lesen zeigt den abgelaufenen Eintrag nicht mehr. Keine Aussage über die tatsächliche Erinnerung eines Modells.
- Identischer Text nach Ablauf erhält neue ID, der alte Eintrag bleibt historisch markiert. Die Zähler für Anzahl neuer Einträge, abgelaufene Einträge und von Mitarbeitern aktiv entfernte Einträge sind verschieden.
- Cap mit fünf vorhandenen Einträgen: drei weitere angenommen, der neunte abgelehnt. Im Plain-Profil ändert ein Edit den Inhalt, ohne die Zahl der Einträge zu ändern.

Die Werte sind rohe Eintragsmetriken des Codes, nicht die publizierte semantische Zahl von Regeln oder ein Qualitätsurteil. Das [Upstream-README](https://github.com/anthropics/multi-agent-political-economy/blob/29170f74b16c08026b782281bc0ea0f052837132/README.md) nennt außerdem einen bekannten Fehler bei der Gewichtsführung eines geteilten Pakets; diese Probe prüft ihn nicht. Kein Modell-, Agenten-, Produkt-, Kosten-, Kontext-, Sicherheits- oder Warenflussnachweis.

Primärquelle: [Originalimplementierung](https://github.com/anthropics/multi-agent-political-economy/blob/29170f74b16c08026b782281bc0ea0f052837132/rule_proliferation/worlds/pantry.py), [Anthropics Forschungsbericht, 09.12.2026](https://www.anthropic.com/research/multi-agent-governance#rule-proliferation). [Einordnung im Auftragsartikel](../../wissen/agentic/ki-agenten-klare-auftraege-geben.md#praxisprobe-regelablauf-ist-keine-textrevision).
