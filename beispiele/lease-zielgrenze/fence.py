"""Deterministische Reihenfolgen mit zwei unabhängigen SQLite-Verbindungen."""
import argparse
import sqlite3

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--mutate-skip-target-fence", action="store_true")
args = parser.parse_args()
print(f"SQLite {sqlite3.sqlite_version}")


def run(case):
    with sqlite3.connect(":memory:", isolation_level=None) as ledger, \
            sqlite3.connect(":memory:", isolation_level=None) as sink:
        ledger.execute("CREATE TABLE task (scope TEXT PRIMARY KEY, generation INTEGER)")
        ledger.execute("INSERT INTO task VALUES ('item', 1)")
        sink.execute("CREATE TABLE target (scope TEXT PRIMARY KEY, fence INTEGER, payload TEXT)")
        sink.execute("INSERT INTO target VALUES ('item', 1, 'initial'), ('other', 1, 'untouched')")

        update = ledger.execute("UPDATE task SET generation=generation+1 WHERE scope=?", ("item",))
        if update.rowcount != 1:
            raise RuntimeError("Handover im Ledger nicht belegt")
        new = ledger.execute("SELECT generation FROM task WHERE scope=?", ("item",)).fetchone()[0]
        if new != 2:
            raise RuntimeError("Falsche neue Generation")

        def write(token, payload):
            return sink.execute(
                "UPDATE target SET fence=?, payload=? WHERE scope=? AND fence<=?",
                (token, payload, "item", token),
            ).rowcount == 1

        if case == "neuer-effekt-zuerst":
            new_ok = write(new, "new")
            stale_ok = write(1, "old")
        else:
            if case == "ziel-fence-zuerst" and not args.mutate_skip_target_fence:
                activation = sink.execute(
                    "UPDATE target SET fence=? WHERE scope=? AND fence<?", (new, "item", new)
                )
                if activation.rowcount != 1:
                    raise RuntimeError("Aktivierung am Ziel nicht belegt")
            stale_ok = write(1, "old")
            before_new = sink.execute("SELECT payload FROM target WHERE scope=?", ("item",)).fetchone()[0]
            print(f"{case}: Ziel vor neuem Effekt = {before_new}")
            new_ok = write(new, "new")

        final = sink.execute("SELECT fence,payload FROM target WHERE scope=?", ("item",)).fetchone()
        other = sink.execute("SELECT fence,payload FROM target WHERE scope=?", ("other",)).fetchone()
        wanted = case == "nur-ledger-wechsel"
        if stale_ok != wanted or not new_ok or final != (2, "new") or other != (1, "untouched"):
            raise SystemExit(f"FAIL {case}: stale={stale_ok}, new={new_ok}, final={final}, other={other}")
        print(f"PASS {case}: alter Effekt {'angenommen' if stale_ok else 'abgewiesen'}")


for name in ("nur-ledger-wechsel", "neuer-effekt-zuerst", "ziel-fence-zuerst"):
    run(name)
