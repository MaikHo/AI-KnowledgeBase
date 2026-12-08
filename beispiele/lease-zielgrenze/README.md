# Lease-Generation: Autorität im Ledger und Schranke im Ziel

Synthetische Probe. Zwei getrennte SQLite-In-Memory-Verbindungen, Python 3.12.16, SQLite 3.53.1, Linux x86_64. Keine Erweiterung oder Netzwerkverbindung erforderlich.

~~~sh
python3 fence.py
# Negativkontrolle: erwarteter Exitcode 1 für den dritten Fall.
python3 fence.py --mutate-skip-target-fence
~~~

Zwei positive Läufe waren bytegleich, 3/3 Spuren; [erwartete Ausgabe](erwartet.txt), SHA-256 `ea4d2edb7426b6901af1a3bae32ca43faeb71580d79cb33fba4ee0280155a305`. Ohne Vorabaktivierung am Ziel wird der alte Effekt dort sichtbar, obwohl der Endwert weiterhin neu ist. Ein separates Objekt bleibt unverändert. Handover und Zieländerung sind keine gemeinsame Transaktion. Keine Echtzeit-Leases, parallelen Prozesse, Authentisierung, Deduplizierung oder Crash-Durability geprüft. [Einordnung](../../wissen/agentic/workflow-checkpoints.md#praxisprobe-ein-lease-wechsel-ist-am-ziel-nicht-sofort-wirksam).
