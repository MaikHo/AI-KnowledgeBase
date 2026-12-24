---
title: "Agent Loop oder Workflow? Checkpoints in .NET"
kind: guide
updated: 2026-12-24
tags: [agentic-ai, orchestration, dotnet, microsoft-agent-framework]
---

# Agent Loop oder Workflow? Checkpoints in .NET

**Kurzurteil:** Sobald Wiederanlauf, Rollen oder Freigaben fachlich wichtig werden, sollte der Workflow diese Entscheidungen explizit abbilden. Den Agenten nur dort einsetzen, wo er tatsächlich interpretieren oder entscheiden muss.

## Fakten

Microsoft Agent Framework bietet Agents und Workflows für .NET. Workflows können nach Supersteps den Ausführungszustand sichern. Die .NET-Doku demonstriert einen `CheckpointManager` im Speicher. So ein In-Memory-Store demonstriert die API, übersteht aber keinen Prozessneustart. Das Projekt steht unter MIT; die Lizenzen von Providern und Modellen sind davon unabhängig.

## Einordnung

| Begriff | Praktische Abgrenzung |
|---|---|
| Agent Loop | Ein Modell entscheidet pro Runde über Antwort, Werkzeug oder nächsten Schritt. |
| Workflow | Anwendungscode legt Zustände und Übergänge fest; ein Agent kann ein einzelner Schritt darin sein. |
| Agent Factory | Hier: Betriebsbegriff für wiederholbare Aufgabenannahme, Ausführung und Nachweis. Keine standardisierte Framework-Funktion. |

Ein Checkpoint ist kein Nachweis, dass eine externe Nebenwirkung exakt einmal ausgeführt wurde. Wenn ein Prozess zwischen Schreiben und Speichern des Checkpoints abstürzt, kann ein wiederholter Schritt dieselbe Aktion erneut auslösen. In einem einfachen System reichen stabile Operations-IDs, ein Eindeutigkeitsconstraint im Zielspeicher und ein expliziter Status. Geheimnisse gehören nicht in serialisierte Checkpoints.

## Praxischeck

1. Synthetisches Ticket in eine strukturierte Aufgabe normalisieren.
2. Einen begrenzten Agentenschritt einen Vorschlag erzeugen lassen; einen deterministischen Prüfer und einen menschlichen Entscheid separat halten.
3. Einen Prozessabbruch vor und nach dem Schreiben eines lokalen Testartefakts simulieren. Wiederanlauf mit dauerhaftem Store prüfen: kein doppeltes Artefakt, sichtbarer Status und nachvollziehbare Entscheidung.
4. Erst dann parallele Agenten oder eine Queue ergänzen. Diese Notiz dokumentiert das Versuchsdesign, keinen durchgeführten Lauf.

## Drei Fehlerfälle für die Abnahme

| Störung | Was der Test zeigen soll |
|---|---|
| Worker stoppt vor dem Seiteneffekt | Der neue Worker kann den Auftrag abschließen. |
| Zieldienst verarbeitet die Aktion, Antwort oder Bestätigung gehen verloren | Eine stabile Operations-ID oder ein Abgleich verhindert eine zweite fachliche Wirkung. |
| Alter Worker läuft nach Lease-Übernahme weiter | Der Task-Store lehnt seine veraltete Lease-Generation ab. Externe Aktionen brauchen einen eigenen Schutz. |

Das [SQLite-Lehrbeispiel](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) zeigt schon den dauerhaften Status und die Bindung an einen Worker, aber noch keine Übernahme nach Ablauf. [Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) erklärt das Crash-Fenster; der [Quellenreview](handbuch-quellenreview.md#stichprobe-3-reservierungsnachweis-ist-kein-wiederanlaufnachweis) grenzt Beispiel und Abnahmetest ab.

Für die Grenze vor dem Seiteneffekt siehe [Tool Calling mit kleinen lokalen Modellen](tool-calling-kleine-modelle.md): Tool-Auswahl, Vertragsprüfung und dauerhaft gespeicherte Mutation sind getrennte Nachweise.

### Sequenz: Antwort fehlt, Wirkung prüfen

Die Sequenz zeigt ein mögliches Wiederanlauf-Protokoll, keinen universellen Framework-Vertrag. Der Worker verwendet dieselbe stabile Operations-ID beim Zielabgleich.

```mermaid
sequenceDiagram
    participant A as Auftragsakte
    participant W as Worker
    participant Z as Ziel
    W->>A: Auftrag übernehmen
    W->>Z: Aktion mit ID
    Note over W,Z: Antwort fehlt
    W->>Z: Wirkung zur ID prüfen
    alt Wirkung belegt
        Z-->>W: Nachweis
        W->>A: Abschluss speichern
    else Wirkung ungeklärt
        W->>A: Unklar vermerken
    end
```

Auf kleinen Bildschirmen lässt sich das Diagramm horizontal verschieben; mit Tastaturfokus auf dem Diagramm auch über die Pfeiltasten.

**Textalternative:** Der Worker übernimmt den Auftrag unter einer gültigen Lease, sendet eine Aktion mit stabiler ID und erhält keine Antwort. Vor einer Wiederholung prüft er das zuständige Ziel anhand dieser ID. Nur bei bestätigter Wirkung darf die Auftragsakte den Abschluss festhalten; bei ungeklärter Wirkung bleiben Status und Nachweis offen. Ein erneuter Versuch ist nur zulässig, wenn der konkrete Zielvertrag die fachliche Wirkung sicher idempotent macht oder der ausgebliebene Effekt belegt und spätes Eintreffen ausgeschlossen ist. Eine Lease allein verhindert keine Wirkung im Ziel.

## Ausgeführtes Crash-Labor: zwei verschiedene Zusagen

Der Worker speichert den Bericht im Ziel und bricht ab, bevor er den Auftrag als abgeschlossen markiert. Im [eigenständigen Crash-Labor mit Startbefehl und Prüfergebnissen](crash-nach-ziel-commit.md) erzeugt blindes Wiederholen einen zweiten Eintrag. Mit stabiler Operations-ID und eindeutiger Speicherung bleibt genau ein Eintrag. Die Lease-Generation schützt hier den **Auftragsabschluss**, nicht automatisch den **Schreibzugriff im Ziel**.

## Welche Runtime lohnt sich für einen ersten .NET-Orchestrator?

- **Ein Host, ein Worker:** Ich würde mit einem .NET-Worker, einer SQLite-Akte, einem Fake-Modell im Test und klaren fachlichen Übergängen anfangen. SQLite serialisiert Schreiber. Halte Reservierung und Abschluss kurz, führe Modell- und Netzwerkaufrufe außerhalb der Schreibtransaktion aus und unterscheide Konflikt, unbekanntes Ergebnis und fehlende Freigabe. Das Labor prüft den Datenvertrag, nicht einen bestimmten .NET-Provider.
- **Mehrere Verbraucher:** Erst bei messbarem Bedarf parallelisieren. PostgreSQL dokumentiert `FOR UPDATE SKIP LOCKED` für konkurrierende Verbraucher einer Queue-ähnlichen Tabelle, aber nicht als vollständige Sicht auf alle Zeilen. Lease, Fencing, Wiederholungsbudget, Fairness, Beobachtung und die Wirkung im Ziel bleiben eigene Aufgaben. Vor dem Wechsel gemeinsame Testfälle für Übernahme und doppelte Effekte plus Durchsatz und Wartezeit messen. PostgreSQL wurde in diesem Labor nicht ausgeführt.
- **Workflow-Framework:** Microsoft Agent Framework speichert Standard-Workflow-Zustand an Superstep-Grenzen. Das modelliert die graphbasierte Ablauflogik, macht aber keinen fachlichen Fremdaufruf atomar. Auch eine Durable-Runtime entbindet davon nicht: Das Azure-Durable-Task-Programmiermodell dokumentiert für **Activities** mindestens einmalige Ausführung. Das ist eine ergänzende Betriebsentscheidung, kein notwendiger Einstieg und kein Nachweis für denselben Vertrag jeder Library-Integration.

Der praktische C#-Vertrag: `TryClaim` liefert Task-ID und Lease-Generation, `TryComplete` verlangt genau diese Generation; die separat aufgerufene Zieloperation erhält eine stabile fachliche Operations-ID. Ein Timeout nach Senden ist zunächst **unbekannter Ausgang**, kein Auftrag zum erneuten Senden. Fehlt im realen Ziel ein belastbarer Deduplizierungs- oder Abfragevertrag, braucht der Workflow einen Abgleich oder einen menschlichen Entscheid.

Für den Schritt vor der Zieloperation siehe das [Freigabelabor in .NET](freigaben-einmalig-dotnet.md): geprüfter Scope, einmaliger Verbrauch und lokale Vormerkung in einer Transaktion.

## Kompatibilitätscheck: Declarative MCP nach einem Checkpoint

**Primärbefund:** [Microsoft Agent Framework .NET 1.28.0](https://github.com/microsoft/agent-framework/releases/tag/dotnet-1.28.0) kennzeichnet einen Breaking Change für **Declarative MCP**: Der eingebaute Pfad benutzt pro Invocation einen eigenen Client, statt seine initialisierte Verbindung über Tool-Aufrufe, Freigabewartezeiten oder Resume hinweg zu cachen. Das ist eine Änderung dieses Frameworkpfads, keine allgemeine Eigenschaft aller MCP-Clients. Die [Workflow-Doku](https://learn.microsoft.com/en-us/agent-framework/workflows/checkpoints) beschreibt Checkpoint-Grenzen separat; die dort zusätzlich beschriebene Python-Änderung für Entry-Checkpoints ist kein Nachweis derselben .NET-Semantik.

**Konsequenz für .NET:** Wenn zwei Toolschritte logisch zusammenhängen, muss ihr Bezug als expliziter Remote-Handle bzw. stabile Operations-ID im autoritativen Workflow gespeichert werden. Ein wiederverwendeter Client garantiert nicht, dass der zweite Aufruf nach einem Neustart noch funktioniert. Wenn der Server beide Aufrufe nur in derselben Verbindung akzeptiert, reicht der Standardpfad mit wechselnden Verbindungen nicht. Prüfe in diesem Fall separat, ob ein Handler mit begrenztem Scope die Verbindung so lange offen hält, wie der Server es verlangt. **Vorgeschlagene Abnahme (nicht ausgeführt):** synthetisches Toolpaar mit explizitem Handle, zwischen Aufrufen Host neu starten, Tool-Ergebnis und Sicherheitsgrenzen am neuen Client prüfen. Zweifelhafte Remote-Wirkung weiter wie im Crash-Labor abgleichen; kein automatisch atomarer Fremdaufruf. [Handbuch Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) grenzt diese beiden Zustände bereits konzeptionell ab.


### Folgeprüfung: Lesbarer Checkpoint ist keine gültige MCP-Freigabe

**Quellenstand 09.12.2026, .NET 1.29.0.** [Release Notes](https://github.com/microsoft/agent-framework/releases/tag/dotnet-1.29.0) und [ADR 0056](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/docs/decisions/0056-dotnet-declarative-mcp-discovery-approval.md) trennen im eingebauten Declarative-MCP-Pfad die Zustimmung zur Tool-Ermittlung von der Freigabe zur Ausführung. Das ist ein Frameworkvertrag, keine allgemeine MCP-Protokollpflicht.

**Im getaggten Code geprüft:** Der [Executor](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI.Workflows.Declarative/ObjectModel/InvokeMcpToolExecutor.cs#L186-L292) unterscheidet beim Wiederanlauf mehrere Fälle. Soweit ein Header-Fingerprint erforderlich ist, führt ein Altstand ohne beide Fingerprint-Felder zu einer neuen Zustimmungsanfrage. Ein unvollständiges Feldpaar oder ein nicht zum Snapshot passender Schlüssel stoppt den Pfad mit Fehler. Bei weiterhin passendem Schlüssel, aber geänderten freigaberelevanten Workflow-Headern fordert der Executor neue Zustimmung an. Fehlt bei gewöhnlichen Tool-Aufrufen die getrennte Zustimmung zur Ermittlung, wird sie erneut eingeholt; die neu gelesene Tool-Definition kann anschließend eine neue Ausführungsfreigabe erfordern. Die Abfrage der Tool-Definition ist nicht deren Ausführung. [Optionen](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI.Workflows.Declarative/DeclarativeWorkflowOptions.cs#L29-L53): Ohne explizit konfigurierten Schlüssel verwendet der Pfad für Header-Fingerprints einen prozesslokalen Schlüssel. Die Rolle des Schlüssels ist nicht die eines Zugangstokens; Schlüsselmaterial und Klartext-Header gehören nicht in Checkpoint-Dateien oder Logs.

**Nachweisgrenze:** Die im [Upstream-Testquellcode](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/tests/Microsoft.Agents.AI.Workflows.Declarative.UnitTests/ObjectModel/InvokeMcpToolExecutorTest.cs#L1995-L2104) kontrollierten Fälle umfassen unveränderte Aufrufzahl beim Schlüsselproblem und genau einen Zielaufruf nach Wiederanlauf mit dem richtigen Schlüssel. Nicht selbst ausgeführt. Diese Assertions belegen weder atomare externe Effekte noch eine Freigabe für beliebige Handlers, Identitäten oder Zielsysteme.

**Folgerung für einen .NET-Host:** Lesbarkeit des Snapshots, gültige Freigabe und feststehende Zielwirkung als drei Beobachtungen abnehmen. Für ein geplantes Update offene Freigaben vorab erfassen und Schlüsselwechsel/Wiederherstellung einplanen; einen fehlenden Schlüssel nicht still durch einen neuen ersetzen. Wenn die Ausführung bereits begonnen haben könnte, bleibt der Abgleich der fachlichen Operations-ID aus [Handbuch Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) unabhängig erforderlich.

**Abnahmeentwurf, nicht ausgeführt:** Mit einem harmlosen synthetischen Zählwerkzeug vor Ausführung einen Checkpoint speichern und in frischen Hostprozessen prüfen: gleicher Schlüssel und unveränderte Freigabedaten ⇒ ein Aufruf; Wechsel des Workflow-Headers ⇒ neue Zustimmung und zunächst null Aufrufe; fehlender oder falscher Schlüssel ⇒ expliziter Fehler und null Aufrufe; älterer Snapshot ohne die erforderliche Zustimmung ⇒ neue Ermittlung statt automatischer Ausführung. Zustimmung, Discovery und tatsächliche Ausführungszahl separat protokollieren, ohne Schlüssel oder Headerwerte zu speichern.

## Praxisprobe: agenticket koordiniert Worktrees, nicht Rechner

**Quellenstand 06.12.2026:** [agenticket, Commit `661152f`](https://github.com/gladyouarehere/agenticket/tree/661152fbbe9f29db5549a172a8e8f124961cba94); [MIT](https://github.com/gladyouarehere/agenticket/blob/661152fbbe9f29db5549a172a8e8f124961cba94/LICENSE). Kleine C99-CLI mit Markdown-Tickets, expliziten Abhängigkeiten und zeitlich begrenzten Claims. [Quellcode](https://github.com/gladyouarehere/agenticket/blob/661152fbbe9f29db5549a172a8e8f124961cba94/agenticket.c) nutzt einen POSIX-Dateilock und atomaren Dateiersatz. Linked Worktrees teilen per Git-Erkennung den lokalen Ticketordner des Haupt-Checkouts. Der veröffentlichte `TICKETS.md`-Index ist eine abgeleitete Momentaufnahme. Ein Git-Push teilt Historie, keine laufende Sperre zwischen getrennten Checkouts auf mehreren Rechnern.

**Ausgeführt:** Linux x86_64, GCC 14.2.0 mit C99, Warnungen als Fehler; Python 3.12.16 als Treiber. Zwei Durchläufe, jeweils frisches synthetisches Git-Repository mit zwei Worktrees. Es gab eine freie und eine davon abhängige Aufgabe. Zwei parallele CLI-Aufrufe bekamen zusammen **genau einen Claim**. Die abhängige Aufgabe blieb bis zum Abschluss der ersten blockiert und war danach aus dem anderen Worktree verfügbar. Ticketdateien lagen nur im Haupt-Checkout. Kein Modell, keine Skill-Installation, keine verteilte Ausführung, kein Test der Upstream-40er-Suite oder von macOS/Windows. [Versuchstreiber](../../beispiele/agenticket-worktrees/probe.py): gepinnte `agenticket.c` mit `cc -std=c99 -O2 -Wall -Wextra -Werror -pedantic agenticket.c -o agenticket` kompilieren, dann den Treiber aus demselben Verzeichnis mit `python3` ausführen.

**Einordnung:** Für mehrere vertrauenswürdige Coding-Agenten auf einem Rechner ist das ein schlanker lokaler Arbeitsvorrat. Ein Claim ist weder Benutzerberechtigung noch Freigabe zur Umsetzung oder zum Merge. Der Lease koordiniert Ticketzustand; bereits begonnene Schreibvorgänge am Code oder externe Effekte stoppt er nicht. Detaildaten eines laufenden Claims gehören nicht ungeprüft in öffentliche Git-Historie. Für mehrere Rechner oder getrennte Cloud-Runner eine gemeinsame autoritative Queue wählen; Git-Issues bleiben der Auftragseingang, Freigabe und idempotente Wirkung bleiben getrennte Verträge. An vorhandenen Projekten oder Ledgers wurde nichts umgestellt.

## Praxisprobe: Ein Claim ist erst nach Commit gültig

Ein `UPDATE … RETURNING` liefert die reservierte Auftrags-ID, bevor die Transaktion abgeschlossen ist. Der Worker startet erst nach dem Commit. Die [eigenständige SQLite-Claim-Übung mit Startbefehl und Gegenprobe](sqlite-claim-erst-nach-commit.md) zeigt außerdem, warum `SQLITE_BUSY` und eine leere Queue zwei verschiedene Aussagen sind.

## Praxisprobe: Wann mehr SQLite-Worker helfen

**Gemessen am 07.12.2026.** Zwei frische Durchläufe, je fünf Wiederholungen pro Variante und 96 zu Beginn verfügbare synthetische Jobs pro Wiederholung. Linux x86_64, ext4, Python 3.12.16, SQLite 3.53.1, WAL und `synchronous=FULL`; ein Thread und eine eigene Verbindung pro Worker, kein geteilter Connection-Handle. Die Messuhr startet an der gemeinsamen Startbarriere, nachdem die Verbindungen offen sind. Reservierung und Abschluss sind separate `BEGIN IMMEDIATE`-Transaktionen. Bei `SQLITE_BUSY` am Transaktionsbeginn zählt das Labor den Fehlversuch und wartet 0,5 ms bis zum nächsten Versuch, mit einem Zeitbudget pro Lauf. Das ist eine sichtbare **Benchmark-Variante**, keine Produktionsvorgabe.

| Worker / synthetische Arbeit | Jobs/s · Median, Lauf A / B | Batch-Wartezeit bis bestätigtem Claim p50 / p95 (ms), A → B | Beobachtete BUSY-Versuche gesamt, A / B |
| --- | ---: | --- | ---: |
| 1 / keine | 476 / 706 | 99 / 192 → 71 / 129 | 0 / 0 |
| 4 / keine | 443 / 632 | 110 / 204 → 71 / 141 | 5.521 / 3.846 |
| 1 / 2,5 ms außerhalb | 198 / 240 | 243 / 461 → 200 / 379 | 0 / 0 |
| 4 / 2,5 ms außerhalb | 430 / 587 | 114 / 209 → 81 / 152 | 3.708 / 2.110 |
| 4 / 2,5 ms in der Claim-Transaktion | 200 / 234 | 243 / 456 → 205 / 389 | 12.229 / 10.556 |

p50/p95 sind jeweils Median der fünf individuellen Laufquantile, **keine Einzel-Request-SLOs**. Die Busy-Zahl zählt erneute Versuche (Claim und Finish) über fünf Wiederholungen; ein Job kann mehrere Versuche auslösen. In allen 50 Messungen wurden alle 96 Jobs genau einmal abgeschlossen und aus einer neuen Verbindung mit dem bestätigten Besitzer zurückgelesen. Eine synthetische falsche Besitzerbindung brach den Lauf mit `FINISH-OWNERSHIP` ab. [Code, vollständige Messdaten und Startbefehl](../../beispiele/wiederanlauf/worker-benchmark/README.md).

**Einordnung:** Bei reiner SQLite-Schreibarbeit waren vier Worker in beiden Serien langsamer als einer. Bei kurzer, parallelisierbarer Wartezeit **außerhalb** der Transaktion erreichten vier Worker rund 2,2× bzw. 2,4× den Durchsatz des einzelnen Workers. Dieselbe Wartezeit **innerhalb** der Claim-Transaktion ließ diesen Vorteil verschwinden und steigerte die Anzahl der Lockkonflikte. Deshalb zuerst Transaktionsdauer und Wartestelle messen; ein Broker oder ein höheres Workerlimit löst keinen serialisierten Schreibabschnitt. Die starken absoluten Schwankungen zwischen den Serien sind ein Grund, nur die Richtung und die gemessenen Bedingungen zu übertragen.

**Grenzen:** Kein Modell, keine CPU-intensive Arbeit, kein serieller Netzwerkdienst, keine Leasing-/Crash-/Multi-Host- oder PostgreSQL-Aussage. Feste Batch-Zufuhr statt offenem Ankunftsstrom; keine Lastobergrenze oder Fairnessgarantie. Das Negativszenario hält absichtlich die SQLite-Sperre mit synthetischer Wartezeit, führt aber keinen echten Zieleffekt aus.

**Primärquellen:** [SQLite: ein gleichzeitiger Writer und BEGIN IMMEDIATE](https://www.sqlite.org/lang_transaction.html#deferred_immediate_and_exclusive_transactions), [WAL: Parallelität und BUSY](https://www.sqlite.org/wal.html), [PRAGMA synchronous](https://www.sqlite.org/pragma.html#pragma_synchronous), [SQLite-Lizenz](https://www.sqlite.org/copyright.html). [Handbuch Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) diskutiert Persistenzaufwand und fachliche Zustandsgrenzen; der hier gemessene Durchsatz ist eine separate Frage.

## Praxisprobe: Ein Admission-Limit tauscht Wartezeit gegen Ablehnungen

Die vorige Batch-Probe startet mit gefüllter Queue. Hier bietet ein Producer dieselben **216 synthetischen Aufträge nach festen Fälligkeitszeiten** an, ohne auf einen vorherigen Abschluss zu warten: 48 im 16-ms-Takt, 120 im 2-ms-Takt und erneut 48 im 16-ms-Takt. Verglichen werden ein Worker ohne Limit, vier ohne Limit und vier mit einem vorab festgelegten Budget von **12 wartenden plus laufenden Aufträgen**. Ein voller Eingang lehnt explizit ab und legt keine Taskzeile an; kein Retry. Kapazitätsprüfung und INSERT liegen in derselben kurzen Schreibtransaktion. Worker simulieren 20 ms Wartearbeit nach dem Claim-Commit, nicht CPU-Arbeit oder Inferenz.

**Gemessen am 07.12.2026:** [Skript](../../beispiele/wiederanlauf/worker-benchmark/queue_burst.py) und [beide Rohmessungen](../../beispiele/wiederanlauf/worker-benchmark/queue-burst-ergebnis.json), Linux x86_64/ext4, Python 3.12.16, SQLite 3.53.1, WAL und `synchronous=FULL`, frische DB je Variante. Der Producer begann seine Eingangsversuche in beiden Durchläufen mit p95 0,1 ms Abweichung gegenüber der Sollspur. p95 unten ist **Sollankunft bis Beginn des Claim-Updates**, nur für tatsächlich erledigte Aufträge (Nearest Rank); Abschlussversuch liegt separat im JSON und ist kein Commit-Zeitstempel. Spannweiten zeigen genau zwei Läufe, keine statistische Unsicherheitsschätzung.

| Variante | Spitze: erledigt / abgelehnt von 120 | p95 bis Claim in der Spitze | p95 bis Claim danach | Größter offener Bestand |
| --- | ---: | ---: | ---: | ---: |
| 1 Worker, unbegrenzt | 120 / 0 | 2261,3–2261,5 ms | 2578,1–2579,2 ms | 129 |
| 4 Worker, unbegrenzt | 120 / 0 | 341,5–342,0 ms | 337,5–337,9 ms | 77 |
| 4 Worker, Budget 12 | 56 / 64 | 40,3 ms | 0,9–1,9 ms | 12 |

Bei Budget 12 wurden **nach** der Spitze 47/48 erledigt, einer noch abgelehnt; vor der Spitze erledigten alle Varianten 48/48. Über eine neue Datenbankverbindung haben wir geprüft, welche angebotenen und angenommenen Aufgaben-IDs tatsächlich als abgeschlossen gespeichert waren. Als Gegenprobe haben wir in einer Arbeitskopie die Kapazitätsprüfung bei der Aufnahme entfernt. Daraufhin schlug die dafür vorgesehene Assertion `ADMISSION-CAP` fehl. Ausführen: `python3 beispiele/wiederanlauf/worker-benchmark/queue_burst.py`.

**Entscheidung:** Vier Worker können Last nach der Spitze nicht sofort abbauen. Die niedrigere p95 mit Budget ist **kein kostenloser Geschwindigkeitsgewinn**: Sie gilt für die 56 angenommenen Fälle, die 64 Ablehnungen verschwinden aus dem Nenner. Für einen Orchestrator Annahmerate und p95 gemeinsam pro Klasse berichten, Überlast als eigenen Status zurückgeben und nach Bedarf eine begrenzte Retry-/Aufschubregel entwerfen. Bereits angenommene dauerhafte Arbeit niemals durch Überlast still verwerfen. Ein Count-Scan über die Tabelle ist nur die kleine Fixture; Parallelität mehrerer Producer, Fairness, anhaltende Überlast, Rückstaus vor dem Producer, produktive Speicher-/CPU-/Modelllast und echte Service-Level-Grenzen sind hier nicht geprüft.

Quellen: [SQLite WAL: Schreibkonkurrenz](https://sqlite.org/wal.html#concurrency), [Transaktionsmodi](https://www.sqlite.org/lang_transaction.html#deferred_immediate_and_exclusive_transactions). [Handbuch Kap. 7.3: Software Factories](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/03_Software_Factories.md) liefert den organisatorischen Rahmen; die Last- und Abnahmegrenzen dieser Probe sind eine separate Vertiefung, nicht aus dem Handbuch abgeleitet.

## Praxisprobe: Ein erfolgreicher Channel-Write bestätigt keinen Auftrag

Ein voller In-Memory-Channel kann `TryWrite(C) == true` melden und C im Modus `DropWrite` dennoch verwerfen. Die [eigenständige C#-Übung mit Startbefehl und Gegenprobe](channel-trywrite-auftragsannahme.md) misst Rückgabewert, gelesene Elemente und Drops getrennt. Für einen dauerhaften Auftrag kommt der bestätigte Commit vor dem Weckhinweis.

## Modellprobe: Aufgabenpriorität ist keine Ausführungsgarantie

Zwei Entscheidungspunkte getrennt halten: **Admission** begrenzt, was aufgenommen wird; **Dispatch** wählt, welcher bereits angenommene Auftrag einen freien Worker erhält. Ein [ASP.NET-Core-Concurrency-Limit](https://learn.microsoft.com/aspnet/core/performance/rate-limit?view=aspnetcore-10.0) kann API-Anfragen begrenzen und in einer festgelegten Reihenfolge puffern. Es ersetzt weder das persistente Auftragsregister noch eine fachliche Dispatch-Regel über mehrere Klassen. [Handbuch Kap. 7.3](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/03_Software_Factories.md) empfiehlt, mit einem Task-Store und einem Worker zu beginnen. Erst beobachtete Konkurrenz rechtfertigt eine zusätzliche Auswahlregel.

**Ausgeführt:** [Deterministische JS-Simulation](../../beispiele/dispatch-fairness/fairness.mjs) zweimal mit identischer Ausgabe; lokal wiederholbar mit `node beispiele/dispatch-fairness/fairness.mjs`. Ein nicht präemptiver Worker, kein I/O; drei Hintergrundaufgaben bei Tick 0 und je eine interaktive Aufgabe bei Tick 0 bis 11. Alle dauern einen Tick. Bei gleichem Eingang werden die Hintergrundeinträge zuerst eingereiht. Gemessen wird Start minus Ankunft, nicht Fertigstellungszeit.

| Auswahl bei freiem Worker | Max. Wartezeit interaktiv | Max. Wartezeit Hintergrund | Hintergrundstarts |
| --- | ---: | ---: | --- |
| FIFO | 3 | 2 | 0, 1, 2 |
| Interaktiv strikt zuerst | 0 | 14 | 12, 13, 14 |
| Höchstens zwei interaktive Starts in Folge, dann ein wartender Hintergrundauftrag | 3 | 8 | 2, 5, 8 |

Die Negativkontrolle setzt den Burst-Grenzwert von 2 auf 99; das Sollorakel erkennt die verschwundene Hintergrundbevorzugung. In einer zweiten Fixture läuft ab Tick 0 ein Hintergrundauftrag acht Ticks; die interaktive Aufgabe kommt bei Tick 1 und wartet trotz Burst-Regel sieben Ticks. **Eine Zusage über Startreihenfolgen ist keine Zeitgarantie.** Ein einzelner schon laufender Job kann die Reaktion länger verzögern als jede faire Auswahlregel am nächsten freien Slot.

**Entwurfsfolge:** Messen, ob der Nachteil vom Warten vor dem Start oder von langen ununterbrechbaren Abschnitten kommt. Erst dann getrennte Admission-Budgets, kleine wiederanlaufbare Schritte oder reservierte Kapazität prüfen. Das Labor belegt die Entscheidung im Modell, nicht Fairness bei realer Parallelität, Dauerlast, Wiederholungen, variabler Joblänge oder GPU-Latenz. Nächste reale Probe: Klassen unter gleicher Last, getrennte Queue-Zeit und Ablehnungen, langer Hintergrundlauf, Wiederaufnahme ohne Doppelwirkung.

## Praxisprobe: Ein Lease-Wechsel ist am Ziel nicht sofort wirksam

Ein Fencing Token ist eine fortlaufende Generation. Ein Ziel, das nur die höchste **bei sich** bekannte Generation speichert, kann eine spätere Anfrage mit niedrigerer Generation abweisen. Daraus folgt nicht, dass es eine neue Generation sofort kennt, sobald sie der Task-Store vergibt. [Chubby §2.4](https://static.usenix.org/events/osdi06/tech/full_papers/burrows/burrows_html/) beschreibt dafür prüfbare Sequencer mit Lock-Generation; entscheidend ist die Validierung durch den Empfänger. Das hiesige Experiment ist kein Nachbau des Chubby-Protokolls.

**Ausgeführt:** [Zwei unabhängige SQLite-In-Memory-Datenbanken](../../beispiele/lease-zielgrenze/README.md), Python 3.12.16/SQLite 3.53.1, Linux x86_64. Alle SQL-Anweisungen einzeln im Autocommit. Das Ledger vergibt immer zuerst Generation 2. Der Zielschreibzugriff vergleicht und aktualisiert seine Generation atomar mit dem Nutzwert. Danach variiert ausschließlich die Aufrufreihenfolge:

| Reihenfolge nach dem Ledger-Wechsel | Versuch von Generation 1 | Ziel am Ende |
| --- | --- | --- |
| Alter Effekt zuerst, dann neuer Effekt | angenommen, alter Wert zwischenzeitlich sichtbar | Generation 2, neuer Wert |
| Neuer Effekt zuerst, dann alter Effekt | abgewiesen, Ziel kennt Generation 2 | Generation 2, neuer Wert |
| Generation 2 im Ziel bestätigt, dann alter und neuer Effekt | abgewiesen, vor dem neuen Effekt bleibt der Ausgangswert sichtbar | Generation 2, neuer Wert |

Ein Test, der nur den Endwert prüft, lässt in allen drei Fällen denselben Zustand durch. Die Probe wertet deshalb jeden Schreibstatus und den Zwischenwert aus. Zwei identische Ausführungen mit 3/3 Reihenfolgen; ohne den separaten Ziel-Fence scheitert der dritte Fall, obwohl sein Endwert unverändert korrekt aussieht. Ein zweites Objekt bleibt in allen Spuren unverändert. Kein verteiltes Timing, HTTP-Dienst, Stromausfall oder Duplikatverhalten geprüft.

**Konsequenz:** Bei einem Ziel, das diese Semantik unterstützt, „Handover aktiv“ erst nach bestätigter Zielgeneration melden. Bei unklarer Bestätigung zunächst den Zustand des Ziels prüfen. Vor diesem Zeitpunkt kann die alte Generation dort noch wirken; die Aktivierung macht keinen bereits eingetretenen Effekt rückgängig. Ohne überprüfbare, atomare Schranke am Ziel darf der Host seine eigene Versionsprüfung nicht als Garantie für externe Schreibvorgänge ausgeben. Die [stabile Operations-ID aus Handbuch Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) beantwortet weiterhin eine andere Frage: ob derselbe fachliche Auftrag bei einer Wiederholung erneut wirkt.

### Ein abgelaufener Claim gibt den Auftrag frei, nicht die Zielwirkung

**Anbieterbefund, 09.12.2026:** [Anthropics Koordinationsversuch](https://www.anthropic.com/research/multi-agent-governance#coordination-failures) simuliert acht Assistenten und misst, ob eine Anfrage bis zur vierten Runde genau einmal erledigt wird. In der Variante mit einem stillen Inhaber wirkte ein exklusiver Claim ohne Timeout nicht: Keine Anfrage wurde erledigt. Mit Timeout erreichten Sonnet 5.5 und Opus 5.5 in genau dieser Variante je 320 von 320 einmalige Erledigungen. Haiku 5.5 erledigte 2 von 80 genau einmal und 78 mehrfach. [Anhang B, Tabelle B3](https://assets.claude.com/370ca1b8e459f5a9ad719f95eaca28eddcc0edfd.pdf#page=5) nennt die Rohzahlen und die unterschiedlichen Stichprobengrößen. Das ist keine garantierte Eigenschaft der Modelle. Ein stiller Inhaber im Versuchsaufbau prüft außerdem nicht, ob dessen früherer Request nach dem Wechsel noch am Ziel wirken kann.

**Entwurfsregel für einen Workflow:** Die Lease im Task-Store regelt, welcher Worker übernehmen darf. Die Schranke am Ziel regelt, welche Generation noch schreiben darf. Eine stabile Operations-ID regelt getrennt, ob eine Wiederholung desselben Auftrags eine zweite Wirkung auslösen darf. Keines davon ersetzt die anderen Prüfungen.

- **Stiller Worker:** Lease ablaufen lassen und nachweisen, dass genau ein anderer Worker übernehmen kann. Ein bloßer Statuswechsel ist noch kein Beleg dafür, dass der Auftrag erledigt wurde.
- **Verspäteter alter Worker:** Den alten Effekt einmal vor und einmal nach Bestätigung der neuen Generation am Ziel prüfen. Nicht nur den Endwert kontrollieren, sondern auch, welche Anfragen angenommen wurden und welcher Zwischenwert sichtbar war. Genau diese Reihenfolge untersucht die [SQLite-Probe oben](#praxisprobe-ein-lease-wechsel-ist-am-ziel-nicht-sofort-wirksam); sie simuliert keine Assistenten und keinen Netzwerkdienst.
- **Wiederholung nach unklarer Antwort:** Dieselbe Operations-ID beibehalten und am Ziel prüfen, ob der fachliche Effekt schon eingetreten ist. Auch ein gültiger Nachfolger darf eine bereits bestätigte Wirkung nicht blind wiederholen.

## Typidentität im Checkpoint ist kein Migrationsvertrag

**Versionierter Quellbefund (09.12.2026):** In [Agent Framework .NET 1.9.0, `TypeId.IsMatch`](https://github.com/microsoft/agent-framework/blob/afa7834e2ec8a93b2224fe7ab184b97fbcaa8c9a/dotnet/src/Microsoft.Agents.AI.Workflows/Checkpointing/TypeId.cs#L72-L89) geht `Assembly.FullName` einschließlich Assembly-Version in den Vergleich ein. In [1.29.0 vom 08.12.2026](https://github.com/microsoft/agent-framework/releases/tag/dotnet-1.29.0) verwendet [`TypeId.IsMatch`](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI.Workflows/Checkpointing/TypeId.cs#L98-L124) stattdessen den einfachen Assemblynamen und den normalisierten Typnamen. Das grenzt den [historischen Fehlerbericht #6466](https://github.com/microsoft/agent-framework/issues/6466) ein: Er beschreibt nicht mehr die Vergleichsregel der geprüften neueren Fassung. Der Aufbau des Workflows wird [separat geprüft](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI.Workflows/Checkpointing/WorkflowInfo.cs#L46-L106), darunter Executor-Zuordnung, Kanten und Typen der Request-Ports.

**Wiederaufbau des Graphen (Quellenprüfung, 11.12.2026):** Im [Microsoft-Beispiel zu .NET 1.29.0](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/samples/03-workflows/Checkpoint/CheckpointAndRehydrate/Program.cs) baut der Host den Workflow vor der Wiederaufnahme neu auf. Für Agenten müssen dabei nicht nur die expliziten IDs, sondern auch gesetzte Namen stabil bleiben. Ein reines Umbenennen kann die Wiederaufnahme älterer Checkpoints verhindern, obwohl sich kein Payload-Typ geändert hat. Anzeigenamen für die Oberfläche deshalb getrennt vom Framework-Namen führen oder die alte Workflow-Definition für wartende Runs verfügbar halten. Als separate Abnahmeprobe zunächst nur den Agentennamen ändern und Ablehnung ohne Zielwirkung prüfen; anschließend mit unverändertem Namen und gleicher ID erfolgreich fortsetzen. Diese Probe wurde nicht ausgeführt.

**Eigene Probe:** [Isoliertes C#-Labor](../../beispiele/checkpoint-typidentitaet/README.md), Linux x64, SDK 10.0.404, NuGet-Pakete 1.9.0 und 1.29.0. Vier Fälle je Version nach JSON-Rundlauf, alle acht erwartungsgemäß: Beide akzeptierten die unveränderte Kennung; nur 1.29.0 akzeptierte eine Kennung mit anderer Assembly-Version. Beide lehnten anderen Assemblynamen und anderen Typ ab. Die Metadatenvariation simuliert nur die Typidentität. Kein Upgrade eines echten laufenden Workflows, kein Modell, kein gemessener externer Effekt.

**Entwurfsregel:** Autoritativen Aufgabenstatus, Freigaben und bestätigte externe Effekte außerhalb des SDK-Checkpoints versionieren. Eine gelockerte Typprüfung migriert weder Felder noch fachliche Bedeutung. Ergänzend zu [Handbuch Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) lautet der nächste Abnahmeschritt: Einen echten synthetischen Run im alten Build vor einer Freigabe stoppen, im Zielbuild den gespeicherten Zustand laden und Berechtigungsprüfung, Fortsetzung sowie Anzahl der Zielwirkungen unabhängig prüfen. Einen unlesbaren oder fachlich inkompatiblen Checkpoint nicht still verwerfen und den Auftrag nicht blind erneut ausführen.

## Quellenprobe: Der nächste Termin ist keine Quittung für diesen Lauf

Am 07.12.2026 im **Quellcode**, nicht als Ausfalltest, geprüft: Open WebUI [v0.13.3](https://github.com/open-webui/open-webui/blob/v0.13.3/backend/open_webui/models/automations.py#L297-L348) und [v0.13.5](https://github.com/open-webui/open-webui/blob/v0.13.5/backend/open_webui/models/automations.py#L418-L469). `claim_due` aktualisiert `last_run_at` und `next_run_at` und committet. Erst danach legt der [Scheduler v0.13.5](https://github.com/open-webui/open-webui/blob/v0.13.5/backend/open_webui/utils/automations.py#L118-L134) die asynchrone Ausführung an; die [Ausführung](https://github.com/open-webui/open-webui/blob/v0.13.5/backend/open_webui/utils/automations.py#L400-L445) prüft den aktuellen Besitzer erst später. `last_run_at` belegt an dieser Stelle den Claim, nicht Start, Ende oder fachliche Wirkung.

**Einordnung:** Der betrachtete Pfad enthält ein Fenster zwischen persistiertem Fortschritt im Zeitplan und der folgenden Ausführung. Daraus folgt keine allgemeine Wiederanlauf- oder Zustellgarantie und auch kein nachgewiesener Produktionsausfall. PostgreSQL-Sperren am Claim verhindern nicht alle Fehler nach dem Commit. Auch der Akteur ist eine getrennte Frage: [Mitbearbeiter einer geteilten Automation](https://github.com/open-webui/open-webui/blob/v0.13.5/backend/open_webui/routers/automations.py#L368-L400) können in diesem Pfad den Zeitplan ändern, die Arbeit wird aber unter dem aktuellen Besitzerkontext geprüft. Auslöser, ausführender Akteur und genehmigter Effekt dürfen nicht synonym behandelt werden.

**Für eigene .NET-Hosts:** Für eine Erinnerung kann ein echter Zustellnachweis entbehrlich sein. Wenn ein geschäftlicher Auftrag aus Fälligkeit entsteht, braucht er eine stabile Vorkommens-ID (Zeitplan-ID plus *nominelle* Fälligkeit), separat persistierte Run-Zustände und einen überprüfbaren Zielbeleg. Zeitfortschritt und Auftrag für dieses Vorkommen gemeinsam speichern oder explizit fehlende Vorkommen per Abgleich erkennen. Autorität am Effektpunkt erneut prüfen, auch bei Retry. Eine Outbox verhindert nicht allein doppelte externe Effekte, wenn das Ziel keine Deduplizierung oder verlässlichen Readback anbietet.

**Konkretes Abnahmeorakel, noch nicht ausgeführt:** Eine synthetische Fälligkeit unmittelbar nach dem Commit des Zeitplans und vor der Ausführung unterbrechen. Nach Neustart muss klar sein, ob dieses eine Vorkommen aussteht, bewusst übersprungen wurde oder eine bestätigte Zielwirkung besitzt. Zweite Probe: denselben Wake zweimal für dieselbe nominelle Fälligkeit liefern; genau eine fachliche Aufgabe, kein blind wiederholter externer Effekt. Nicht nur prüfen, dass ein neuer nächster Termin angezeigt wird. Das konkretisiert [Handbuch Kap. 7.6 zu Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) für wiederkehrende Aufgaben.


## Quellenprobe: Konfliktfreiheit ist keine lesbare Empfangsquittung

**Stand 08.12.2026, PostgreSQL 18.** Für neuere Installationen siehe [PostgreSQL 19: Auftragsaufnahme mit `DO SELECT`](../dotnet/postgresql-auftragsaufnahme-mit-do-select.md). Die Datenbank soll denselben fachlichen Auftrag bei wiederholter Einlieferung nur einmal anlegen. Ein eindeutiger Schlüssel verhindert doppelte Zeilen; er garantiert aber nicht, dass die zweite Anfrage im selben SQL-Statement die gewinnende Zeile lesen kann.

**Dokumentiert:** Bei `READ COMMITTED` verwendet jedes Statement seine eigene Momentaufnahme. `INSERT ... ON CONFLICT DO NOTHING` kann dennoch an einer konkurrierenden Zeile scheitern, die für diese Momentaufnahme nicht sichtbar ist. Schreibende CTEs und die Hauptabfrage eines `WITH` arbeiten mit derselben Momentaufnahme; die Hauptabfrage erfährt Änderungen der CTE über `RETURNING`, nicht durch erneutes Lesen der Basistabelle. [Isolation §13.2.1](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED) · [Schreibende CTEs §7.8.4](https://www.postgresql.org/docs/18/queries-with.html#QUERIES-WITH-MODIFYING).

**Im getaggten Upstream-Test geprüft, nicht selbst ausgeführt:** PostgreSQL `REL_18_0` hält zwei konkurrierende Sessions an demselben Schlüssel an. Nach Commit der ersten Transaktion sieht ein separates `SELECT` in der zweiten Session die erste Zeile; nach Rollback der ersten kann die zweite selbst einfügen. [Spezifikation](https://github.com/postgres/postgres/blob/REL_18_0/src/test/isolation/specs/insert-conflict-do-nothing.spec) · [Versionierter Soll-Output](https://github.com/postgres/postgres/blob/REL_18_0/src/test/isolation/expected/insert-conflict-do-nothing.out). Der Upstream-Test enthält nicht die nachfolgend hergeleitete eigene CTE-Variante.

**Folgerung für einen Host:** Eine einzelne CTE aus `INSERT … DO NOTHING RETURNING` plus Fallback-`SELECT` auf der Basistabelle kann bei diesem Interleaving leer bleiben. Das ist weder „Auftrag wurde nicht angelegt“ noch eine Quittung. Unter `READ COMMITTED` mit einem **separaten** Folgestatement denselben fachlich gescopten Schlüssel lesen, den gebundenen Payload-Digest vergleichen und erst den bestätigten Store-Zustand melden. Bei abweichendem Digest ist es ein fachlicher Konflikt und kein Replay. Ist der Datensatz weiterhin nicht sichtbar (etwa bei Löschung), mit einem begrenzten, expliziten Ergebnis reagieren, nicht blind einen externen Effekt wiederholen. Die Empfehlung setzt einen während des Wiederholungsfensters gebundenen Schlüssel voraus. `DO UPDATE` als vermeintliches No-op ist ein Schreibpfad, dessen Trigger und Auditwirkung separat zu prüfen sind.

**Versuchsaufbau:** Zwei physische PostgreSQL-Sitzungen plus beobachtende Testverbindung. A inseriert und hält den Commit; B startet die CTE. Erst wenn die Testverbindung B beim Warten auf A beobachtet, A freigeben, ohne feste Wartezeit. Abnahme: A-Commit ⇒ CTE leer und separates B-Select findet A; A-Rollback ⇒ B erhält die eigene Zeile; bereits vor B bestätigte Zeile ⇒ CTE-Fallback findet sie; gleicher Schlüssel und anderer Digest ⇒ Host meldet Konflikt ohne Effekt. Jedes Ergebnis und der endgültige Zeilenzähler werden getrennt geprüft. **Ausgeführt am 09.12.2026:** [Mehrverbindungsprobe](../../beispiele/postgresql-auftragsaufnahme/receipt_snapshot_probe.py) unter Debian 13 x64, PostgreSQL 18.7 (PGDG), Python 3.12.16; zwei frisch angelegte Labordatenbanken, identische Ausgabe. Drei physische Verbindungen, lokaler TCP-Loopback ohne externen Listener. Die Testverbindung verifizierte mit `pg_blocking_pids` und dem Warteereignis, dass B wirklich auf A wartete, bevor A freigegeben wurde. Der Testserver wurde danach gestoppt.

| Fall | Erste CTE-Antwort | Getrenntes Lesen |
| --- | --- | --- |
| A hält dieselbe ID und committet | Leer | `A`; genau eine Zeile |
| A hält dieselbe ID und rollt zurück | `B` | `B`; genau eine Zeile |
| A war schon vor B committet | `A` aus dem Fallback | Vergleich: gleiche Nutzlast = Replay, abweichende = Konflikt; anderer Projektscope bleibt getrennt |

Die einfachen Strings stehen für einen im Host gebundenen Payload-Digest. Der Versuch prüft weder externe Nebenwirkungen noch `REPEATABLE READ`, Failover, Aufbewahrung oder Produktionslast. Nachvollziehen nur gegen eine explizit leere, lokale Labor-DB: `PGHOST=127.0.0.1 PGPORT=<Lab-Port> PGUSER=<Lab-Rolle> python3 beispiele/postgresql-auftragsaufnahme/receipt_snapshot_probe.py intake_lab_cte`. Die Probe legt eine Testtabelle an und verweigert den Start ohne Labor-Namen. [PostgreSQL 18: `pg_blocking_pids`](https://www.postgresql.org/docs/18/functions-info.html).

Das ergänzt [Handbuch 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) und dessen [sequenzielles SQLite-Beispiel](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) um eine PostgreSQL-spezifische Frage. Es ist kein Fehlerbefund am SQLite-Beispiel.

## Quellenprobe: Ausführungsprotokoll vom Zeitplan trennen

**Dokumentarisch geprüft am 09.12.2026, kein neuer Laufzeitversuch.** [OpenTelemetry 1.63.0](https://github.com/open-telemetry/opentelemetry-specification/blob/v1.63.0/specification/logs/data-model.md#field-timestamp) unterscheidet den Zeitpunkt am Ursprung (`Timestamp`) von der Beobachtung durch die Sammlung (`ObservedTimestamp`). Ist der Ursprung unbekannt, darf dessen Zeitfeld fehlen. Die Spezifikation liefert Log-Felder, aber weder fachliche Quittungen noch einen Auftragsspeicher. [Handbuch Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) grenzt konsistenten Wiederanlauf bereits vom Event-Log ab; im [SQLite-Beispiel](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) gibt es bewusst keine externen Effekte.

**Für einen eigenen Host:** Pro Ausführungsversuch etwa `run_id`, `trigger_kind` (Zeitplan/manuell), geplanten Zeitpunkt, tatsächlich beobachteten Start, Ende und Zeitpunkt der Protokollierung getrennt speichern. Ein direkter manueller Start wird separat protokolliert und verändert den nächsten automatischen Termin nicht automatisch. Eine bloße Startanforderung bekommt keinen erfundenen Zeitstempel im Feld „gestartet“. Bei Wiederholung bleibt die fachliche Auftrags-ID stabil, die Ausführungs-ID kann neu sein.

| Zählt was? | Beleg / Abgrenzung |
| --- | --- |
| Geprüfte Quellen und geprüfte Projektionen | Je Quelle bzw. Ziel erst zählen, wenn die jeweils definierte Prüfung abgeschlossen ist. Beide Zahlen haben unterschiedliche Grundgesamtheiten. |
| Erkannte, bereits vorhandene und neu übernommene Schlüssel | Erkannte Schlüssel innerhalb eines Laufs eindeutig machen. Vorhandene aktive **oder archivierte** Einträge sind kein Neuzugang. Neu übernommen erst nach dauerhaft bestätigtem Schreibvorgang mit passendem Schlüssel zählen. |
| Klärung und Fehler | Ein nicht erreichbares System ist kein leeres Suchergebnis. Bei unbekannter Zielwirkung „ungeklärt“ führen und nachlesen; niemals als bestätigten Übergang zählen. Null setzt eine tatsächlich vorgenommene Prüfung voraus. |

**Abnahmevorschlag, noch nicht ausgeführt:** Eine Test-Fixture liefert aus zwei erreichbaren Quellen drei geeignete Schlüssel. Zwei sind bereits bekannt, einer wird neu gespeichert. Eine dritte Quelle ist nicht erreichbar. Erwartet: zwei geprüfte Quellen, drei erkannte Schlüssel, zwei vorhandene, eine bestätigte Übernahme und ein Quellfehler. Ein separater Fehlerfall verliert die Antwort nach dem Speichern; bis zum bestätigten Readback bleibt der Ausgang ungeklärt, kein zweiter Schreibversuch auf Verdacht. Die tabellarische Ansicht ist nur eine Projektion. Ein Log oder ein Summenzähler darf weder eine fehlende Autorisierung ersetzen noch allein einen Wiederanlauf auslösen.

## Asynchrone Tools: „Läuft“ ist kein fertiges Ergebnis

**Anbieterprotokoll, Quellenprüfung am 18.12.2026:** In der [Claude Messages API](https://platform.claude.com/docs/de/agents-and-tools/tool-use/async-tools#wie-asynchrone-tools-funktionieren) meldet die Anwendung mit `tool_result` und `status: "running"`, dass ein Ergebnis noch aussteht. Unabhängige Schritte können weitergehen; das endgültige Ergebnis wird später dem ursprünglichen Tool-Aufruf zugeordnet. Die Messages API startet oder überwacht den Job nicht, setzt keine eigene Frist dafür und hält während des Wartens keine Verbindung offen. Das beschreibt die Messages API, nicht Ollama oder andere Provider.

**Eigener Entwurf für einen lokalen Host:** Den Job mit einem stabilen, fachlichen Schlüssel in einer persistenten Auftragsakte speichern; den Provider-Aufruf separat zuordnen. `läuft`, `Wartezeit abgelaufen` und `abgeschlossen` unterscheiden. Die Frist für das Warten beendet nicht automatisch die Arbeit des Workers. Ein spätes Ergebnis darf nur dem passenden Job und der aktuellen Generation zugeordnet werden. Dieselbe bestätigte Meldung darf den Folgeschritt nicht zweimal freigeben. Wenn der Zielzustand nach einer unterbrochenen Verbindung unbekannt ist, zuerst nachlesen, nicht auf Verdacht erneut ausführen.

**Synthetische Testskizze, nicht ausgeführt:** Eine lokale Auftragsakte, einen Fake-Worker und eine künstliche Uhr verwenden. Derselbe Prüfsatz lässt sich in Python und C# umsetzen; er benötigt weder einen Provider noch eine Cloud.

| Fall | Eingabe | Erwarteter Nachweis |
| --- | --- | --- |
| Verbindung bricht ab | Fake-Worker übernimmt den Job, dann geht die Antwort verloren. Host neu starten. | Den bestehenden Job über denselben Schlüssel wiederfinden. Kein zweiter Start. Ein unabhängiger Schritt darf weiterlaufen, der abhängige wartet. |
| Ergebnis kommt doppelt | Denselben Abschluss zweimal für denselben Job und dieselbe Generation liefern. | Genau ein gespeicherter Abschluss und genau eine fachliche Freigabe. Ein doppeltes Event ist keine zweite Zielwirkung. |
| Ergebnis kommt zu spät | Erst die lokale Wartefrist verstreichen lassen, dann den Abschluss liefern. Varianten: Generation unverändert oder bereits ersetzt. | Bei unveränderter Generation Ergebnis nach Prüfung einmal übernehmen; bei ersetzter Generation den neueren Zustand nicht überschreiben. Die Frist allein ist kein Erfolg oder bestätigter Abbruch. |

Das ist eine Abnahmeskizze für das Verhalten eines eigenen Hosts, keine getestete Integration der Messages API. Bei außenwirksamen Tools zusätzlich prüfen, ob der fachliche Schlüssel auch im Ziel eindeutig ist oder die Wirkung dort verlässlich abgeglichen werden kann.

## Quellenprüfung: UI-Verlauf und pausierte Ausführung sind zwei Speicher

**Stand 10.12.2026; dokumentierter Python-Integrationspfad, kein eigener Laufzeittest.** Microsoft unterscheidet beim AG-UI-Adapter zwei Zustände: Der Thread-Snapshot hält den von der Oberfläche benötigten Gesprächs- und Anzeigezustand. Der Workflow-Checkpoint hält den Ausführungszustand der Executor und die wartenden Anforderungen. Ein aus der Historie wieder angezeigter Dialog reicht daher nicht aus, um auf eine frühere Freigabeanforderung zu antworten. [Microsoft Learn: AG-UI und Workflows](https://learn.microsoft.com/en-us/agent-framework/integrations/by-component/ui/ag-ui/workflows#persist-and-resume-workflow-checkpoints).

Bei einer dokumentierten Unterbrechung kann der Client die vom Adapter gelieferte Checkpoint-ID zusammen mit der Antwort auf die wartende Anforderung zurückgeben. Der Adapter stellt den Zustand vor Zustellung der Antwort wieder her und prüft bei neuen Checkpoints die Zuordnung zu Snapshot-Scope und Thread. Das ersetzt keine Endpunkt-Autorisierung, keine fachliche Freigabeprüfung und keinen Nachweis einer bereits erfolgten Zielwirkung. Der Beispiel-Store im Speicher überlebt keinen Prozessneustart. Die entsprechende Implementierung für .NET ist damit nicht belegt. [Unterbrechung und Checkpoint-Bindung](https://learn.microsoft.com/en-us/agent-framework/integrations/by-component/ui/ag-ui/workflows#persist-and-resume-workflow-checkpoints) · [Wartende Anforderungen beim Wiederanlauf](https://learn.microsoft.com/en-us/agent-framework/workflows/human-in-the-loop).

**Abnahmevorschlag:** Mit einer harmlosen Testaufgabe vor einem Freigabepunkt stoppen. Nach Prozessneustart getrennt prüfen: (1) Die Oberfläche zeigt den alten Thread. (2) Die richtige, noch offene Anforderung ist erneut adressierbar; ein anderer Scope wird abgewiesen. (3) Der Host prüft die Freigabe neu und verarbeitet die fachliche Wirkung höchstens einmal. Dieselbe Oberfläche muss „Verlauf verfügbar, Fortsetzung nicht möglich“ anzeigen können, falls nur der UI-Zustand geladen wurde. Das ergänzt die Wiederanlaufgrenze aus [Handbuch 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md), statt eine neue Quelle der Aufgabenwahrheit einzuführen.

## CodeClimb: Über Nacht arbeiten heißt nicht, eine Sitzung offen halten

[Paul Iusztin berichtet](https://www.linkedin.com/posts/pauliusztin_i-built-an-ai-agent-that-runs-for-12-hours-share-7535640515220897793-V_Oy/) von einem ausgewählten Lauf mit 26 Experimenten in 11,8 Stunden für 74,63 US-Dollar. Das ist keine Preis- oder Qualitätsprognose. Das [Projekt-README am geprüften Commit](https://github.com/itsdecodingai/codeclimb/blob/b36ff18421417d70c7362a16f3bbbb268cce8435/README.md) nennt für die Knotenextraktion F1 0,764 auf Dev und 0,738 auf Test. Der Coding-Agent sieht den Dev-Split nicht direkt, bekommt aber Rückmeldung aus der Bewertung für die nächste Runde. Dev ist damit Teil der Optimierung und nicht der unabhängige Abschlusstest.

Im [Orchestrator-Quellcode](https://github.com/itsdecodingai/codeclimb/blob/b36ff18421417d70c7362a16f3bbbb268cce8435/inngest/codeclimb/functions.ts#L156-L196) wartet der Elternlauf bei fehlendem Modellguthaben auf ein Resume-Ereignis mit passender Nacht-ID. Die gestoppte Auswertung erhält beim Neustart eine neue Schritt-ID. Gespeicherte Schrittergebnisse halten den Ablauf zusammen, nicht ein ständig wachsender Modellkontext. [Inngest](https://www.inngest.com/docs/durable-execution/best-practices) weist auf den Grenzfall hin: Eine externe Aktion kann schon erfolgt sein, bevor das Schrittergebnis gespeichert wurde. Für einen eigenen Agent Host deshalb separat nachweisen, dass beim Wiederanlauf keine externe Wirkung doppelt ausgeführt wird und dass bei Abbruch der Worker tatsächlich endet.

**Wartezeit des Elternlaufs und Ende des Kindlaufs sind getrennt.** Laut [Inngest TypeScript SDK v4](https://www.inngest.com/docs/reference/typescript/functions/step-invoke) kann die gestartete Funktion nach einem `step.invoke`-Timeout weiterlaufen. Auch ein [Zeitlimit am Funktionslauf](https://www.inngest.com/docs/durable-execution/guides-and-advanced/cancellation/timeouts) ist keine Garantie, dass eine gerade laufende externe Operation sofort endet. Statusvorschlag für eine eigene Oberfläche: zuerst „Wartezeit abgelaufen“, dann nach bestätigtem Worker-Ende „beendet“. Vor einem Ersatzlauf die ursprüngliche Run-ID nochmals prüfen; ein spätes Ergebnis darf den freigegebenen Stand nicht still überschreiben. Quellenprüfung, kein reproduzierter Lauf.

**Eigener Abnahmevorschlag:** Kleines synthetisches Repo, feste Eval-Version, Abbruch nach einer ausgewerteten Runde und Resume ohne Wiederholung der bestätigten Runde. Danach die beste Revision einmal gegen getrennte Testfälle bewerten. Kein eigener CodeClimb- oder Inngest-Lauf; keine Empfehlung zur Einführung eines Dienstes.

## Vertiefung

[Planner und Writer mit Microsoft Agent Framework](design-patterns-maf-planner-writer.md) zeigt den Gegenfall: ein getypter In-Process-Workflow mit eindeutigem Abschluss, aber ohne persistenten Task oder Freigabe.

## Quellen

- [Microsoft Agent Framework: Überblick](https://learn.microsoft.com/agent-framework/overview/)
- [Microsoft Learn: Workflow-Checkpoints](https://learn.microsoft.com/en-us/agent-framework/workflows/checkpoints)
- [Microsoft Learn: Human-in-the-loop](https://learn.microsoft.com/en-us/agent-framework/workflows/human-in-the-loop)
- [Repository-Lizenz](https://github.com/microsoft/agent-framework/blob/main/LICENSE)
- [SQLite: Transaktionen und Sichtbarkeit](https://www.sqlite.org/isolation.html), [UPSERT](https://www.sqlite.org/lang_upsert.html) und [RETURNING](https://www.sqlite.org/lang_returning.html).
- [PostgreSQL 18: Sperrklauseln und SKIP LOCKED](https://www.postgresql.org/docs/18/sql-select.html#SQL-FOR-UPDATE-SHARE).
- [Microsoft Learn: Durable Task, Orchestrators und Activities](https://learn.microsoft.com/en-us/azure/azure-functions/durable-functions-types-features-overview).

## Temporal: Ein Timeout macht einen Versuch nicht rückgängig

**Quellenprüfung: 11.12.2026.** [Temporal unterscheidet](https://docs.temporal.io/encyclopedia/detecting-activity-failures) `Start-To-Close` für einen einzelnen Activity-Versuch und `Schedule-To-Close` für die gesamte Activity einschließlich Wiederholungen und Wartezeiten. Der Ablauf eines Versuchs stoppt den bereits laufenden Worker-Code nicht zwingend; Temporal verwirft ein zu spät gemeldetes Ergebnis. Unter der Retry Policy kann ein neuer Versuch starten, obwohl ein alter im Ziel bereits geschrieben hat oder noch arbeitet. Das verworfene Ergebnis ist keine zurückgerollte Wirkung.

**Abnahmevorschlag, nicht ausgeführt:** Eine synthetische Zieloperation im ersten Versuch sichtbar festschreiben, die Rückmeldung bis nach dem Timeout zurückhalten und einen zweiten Versuch zulassen. Dann getrennt prüfen: Was gilt in der Workflow-Historie als abgeschlossen, und wie viele Zieländerungen sind anhand derselben fachlichen Operations-ID nachweisbar? Heartbeats helfen beim Erkennen von Ausfällen und beim Wiederaufnehmen, ersetzen aber keinen Abgleich im Ziel. Das [Handbuch Kap. 12.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/05_Langzeitaufgaben.md) ergänzt dazu den Worker-Neustart mit erhaltenen Artefakten. Kein eigener Temporal-Test; die Aussagen beziehen sich auf die dokumentierten Activity-Timeouts, nicht auf jedes Workflow-Framework.

## Temporal: Warten auf einen Worker ist kein fehlgeschlagener Versuch im Ziel

**Gezielte Nachprüfung vom 11.12.2026.** [Temporal: Schedule-To-Start](https://docs.temporal.io/encyclopedia/detecting-activity-failures#schedule-to-start-timeout) beschreibt `Schedule-To-Start` als Grenze vom Einreihen eines Activity-Tasks bis zur Übernahme durch einen Worker. Diese Grenze gilt je Task und ihr Ablauf ist **nicht automatisch wiederholbar**, unabhängig von der Retry Policy: Der nächste Versuch würde sonst erneut in derselben Queue landen. Anders bei einem abgelaufenen `Start-To-Close` nach Annahme durch den Worker: Abhängig von der Retry Policy kann ein neuer Versuch starten. `Schedule-To-Close` begrenzt die gesamte Activity. Die drei Eigenschaften sind in [ActivityOptions des .NET SDK 1.22.0](https://github.com/temporalio/sdk-dotnet/blob/1.22.0/src/Temporalio/Workflows/ActivityOptions.cs) getrennt; die Aussage zur Retry-Entscheidung stammt aus der Temporal-Dokumentation, nicht aus der C#-Eigenschaft allein.

**Für den Betrieb:** Queue-Wartezeit getrennt von Ausführungszeit messen. Bei einer eigenen Umleitung die zulässige Ersatz-Queue als bewusste Workflow-Entscheidung modellieren, nicht durch die normale Retry Policy voraussetzen. Das [Handbuch Kap. 12.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/05_Langzeitaufgaben.md) fordert begrenzte Wiederholungen und ein Gesamtbudget; diese beiden Fehlerarten gehören in unterschiedliche Betriebszustände.

**Abnahmevorschlag, nicht ausgeführt:** Eine leere Test-Queue mit kurzer Wartegrenze gegen einen gestarteten, gezielt blockierten Worker stellen. Im ersten Fall keine gestartete Activity für den fraglichen Task und keinen automatischen Folgetask erwarten; im zweiten den Retry gemäß Test-Policy getrennt von möglichen Wirkungen im Ziel prüfen. Keine Aussagen zu gemessener Latenz, anderen SDKs oder eigenen Betriebsdaten.

## Temporal: Neue Event-Historie, gleicher fachlicher Auftrag

**Quellenprüfung der [.NET-Dokumentation](https://docs.temporal.io/develop/dotnet/workflows/continue-as-new), 11.12.2026.** Continue-as-New hält die Workflow-ID, vergibt aber eine neue Run-ID und beginnt eine frische Event-Historie. Der neue Run bekommt die übergebenen Workflow-Parameter. Daher die fachliche Auftrags-ID, die letzte geprüfte Revision und Referenzen auf unbeantwortete Entscheidungen als Fortsetzungszustand modellieren, statt auf den Methoden- oder Chatkontext des alten Runs zu vertrauen. Bei Updates oder Signals empfiehlt die Dokumentation den Wechsel im Hauptworkflow erst nach Abschluss laufender Handler, etwa über `Workflow.AllHandlersFinished`. Das ist keine Quittung über externe Zieleffekte.

**Prüfidee, nicht ausgeführt:** Eine synthetische Entscheidung in einem noch laufenden Handler verarbeiten. Den Übergang erst nach dessen Ende zulassen. Die stabile Workflow-ID, zwei verschiedene Run-IDs und den übertragenen Auftragsstand separat prüfen. Einen externen Zielbeleg über die stabile fachliche Operations-ID abgleichen, nicht aus der neuen Run-ID einen zweiten Auftrag ableiten. Das ergänzt die im [Handbuch Kap. 12.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/05_Langzeitaufgaben.md) beschriebene Wiederaufnahme aus persistentem Zustand. Keine Aussage über getestete SDK-Releases oder einen produktiven Worker.

### Temporal: Eine unterdrückte Warnung wartet keinen Handler ab

**Quellenprüfung, 11.12.2026.** Laut der [.NET-Dokumentation zu Message Passing](https://docs.temporal.io/develop/dotnet/workflows/message-passing#ensure-your-handlers-finish-before-the-workflow-completes) kann die Hauptmethode enden oder Continue-as-New auslösen, während ein asynchroner Signal- oder Update-Handler noch auf eine Activity wartet. `Workflow.WaitConditionAsync(() => Workflow.AllHandlersFinished)` wartet auf die Handler. `UnfinishedPolicy` kann dagegen pro Handler die Warnung über unvollendete Arbeit unterdrücken. Das ist kein Warten und kein Ersatz für die Übernahme eines offenen fachlichen Schritts in die nächste Run-Revision. Laut derselben Quelle können Handler sogar vor der Hauptmethode laufen; ihr Zugriff auf noch zu initialisierenden Zustand braucht daher eine ausdrückliche Bedingung.

**Prüfidee, nicht ausgeführt:** Eine synthetische Update-Anfrage zunächst an einem kontrollierten Signal warten lassen. Die Variante mit Wartebedingung muss den Abschluss verzögern; das Abschalten der Warnung ist keine positive Abnahme. Client-Ergebnis, persistente Entscheidung und Zielwirkung getrennt prüfen. Das konkretisiert den [Wiederanlauf aus persistentem Zustand](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/05_Langzeitaufgaben.md). Kein eigener SDK- oder Worker-Test.

[Codex Persistent Mode und Goal Mode](codex-persistent-mode-und-goal.md) sind Produktfunktionen; der Status „Resting“ ist kein Wiederanlaufbeleg.

**Parallelitätsgrenze ist kein Limit für wartende Aufträge (Quellenprüfung 13.12.2026).** Laut [Inngest-Dokumentation](https://www.inngest.com/docs/guides/concurrency) zählt `concurrency` gleichzeitig ausgeführte Schritte. Ein Run, der auf einen späteren Schritt oder ein Ereignis wartet, zählt nicht als gerade ausgeführter Schritt. Deshalb eigene Obergrenzen für angenommene und wartende Aufträge, Queue-Alter oder Modellressourcen nicht durch diese eine Option ersetzen. Das ist eine dokumentierte Eigenschaft der Inngest-Schrittplanung, keine Messung der eigenen Worker- oder GPU-Auslastung.

### Inngest: Alte Ergebnisse, neuer Schrittcode

[Inngest, Versioning](https://www.inngest.com/docs/durable-execution/guides-and-advanced/versioning), geprüft am 13.12.2026: Ein laufender Workflow verwendet beim Fortsetzen aktuellen Funktionscode, kann unter unveränderter Schritt-ID aber das bereits gespeicherte Ergebnis einer älteren Fassung erhalten. Ein umbenannter Schritt gilt dagegen als neuer Schritt und kann beim Erreichen nochmals ausgeführt werden. Eine stabile ID ersetzt daher keine Prüfung des Datenformats.

**Praktischer Abnahmefall:** Ein synthetischer Lauf wartet nach einem Schritt, dessen Ergebnis in Version 1 nur `documentId` enthält. Nach einer Änderung erwartet der nächste Schritt zusätzlich `revision`. Beim Fortsetzen muss das alte Ergebnis ausdrücklich unterstützt oder kontrolliert abgewiesen werden; ein neuer Lauf prüft separat das neue Format. Bei nicht kompatibler Änderung beschreibt Inngest eine zweite Funktions-ID mit disjunkten Triggern und Abwicklung der alten Läufe. Für Schritte mit Außenwirkung bleibt ein separater fachlicher Idempotenznachweis nötig. Quellenprüfung, kein Deployment- oder Laufzeittest.
