---
title: "Menschliche Freigaben einmalig und revisionsfest einlösen (.NET)"
kind: guide
updated: 2026-12-05
tags: [agentic-ai, dotnet, orchestration, human-in-the-loop, sqlite, governance]
---

# Menschliche Freigaben einmalig und revisionsfest einlösen (.NET)

**Kurzurteil:** Eine Freigabe ist kein „Ja“ im Chat. Der Host muss sie an einen genau bestimmten Vorschlag binden und den Verbrauch zusammen mit einem dauerhaften Arbeitsauftrag speichern. Ein passender Hash schützt den Inhalt, verhindert für sich allein aber weder doppelte Nutzung noch einen erneuten Aufruf nach einem Prozessabbruch.

## Was das Labor absichert

Das [Handbuch Kap. 7.5: Human in the Loop](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/05_Human_in_the_Loop.md) beschreibt eine Prüfung von Umfang, Identität, Ablauf und Berechtigungen. Das zugehörige [Python-Lehrbeispiel](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/approval.py) prüft den Anspruch gegen einen Vorschlag; es verbraucht eine Freigabe nicht dauerhaft. Das ist eine Grenze des didaktischen Beispiels, kein Beleg für einen Fehler des Kapitels.

Der [C#-Versuch](../../beispiele/freigaben-net/Program.cs) ergänzt genau diese Grenze:

1. Der Host speichert die aktuelle Revision und den Fingerabdruck eines Vorschlags. Er umfasst **Auftrag, Revision, Operation, Zielressource und exakten Inhalt**. Ein alter Stand kann nicht zurückgeschrieben werden.
2. Der getrennte Freigabekanal prüft die Identität des Menschen und bestätigt genau den dargestellten Stand. Ist inzwischen eine andere Revision aktiv, lehnt bereits die Ausgabe der Freigabe ab. Die Akte speichert freigebende und ausführende Identität, Ablauf und Freigabe-ID.
3. Der Worker muss beim Einlösen weiterhin zur Aktion und Ressource passen. Das bedingte SQL-Update prüft gleichzeitig aktuelle Revision und Hash, Worker, Ablauf, Widerruf sowie Nichtverwendung. **Verbrauch und Eintrag der dauerhaften Operation liegen in derselben SQLite-Transaktion.**
4. Die Operation hat eine eigene Eindeutigkeitsregel, unabhängig von der zufälligen Freigabe-ID. Im Labor ist ihre ID der Fingerabdruck des Umfangs. Zwei Freigaben für exakt dieselbe Operation erzeugen deshalb nicht zwei Einträge. Soll ein inhaltlich identischer Vorgang fachlich zweimal stattfinden dürfen, braucht er zwei zuvor bewusst unterschiedene Operations-IDs im bestätigten Auftrag.

## Nachvollziehbarer Nachweis

```sh
cd beispiele/freigaben-net
dotnet restore --locked-mode
dotnet run -c Release --no-restore
```

**Ausgeführt am 05.12.2026:** Linux x64, .NET SDK 10.0.404, Runtime und `Microsoft.Data.Sqlite` 10.0.15, SQLite 3.53.3. Die [Abhängigkeiten sind festgeschrieben](../../beispiele/freigaben-net/packages.lock.json). Kein LLM, keine Produktdaten, keine tatsächliche externe Aktion. Das Programm prüft die Akte nach jedem Fall über eine neue Verbindung und beendet sich bei einer fehlgeschlagenen Assertion. Zehn zusätzliche vollständige Durchläufe bestätigten alle fünf Fallgruppen, einschließlich Konkurrenz und Kindprozess-Abbruch. Das ist keine Durchsatzmessung und kein plattformübergreifender Nachweis.

| Fall | Beobachtete Folge |
|---|---|
| Geänderter Text, falsche Ressource, anderer Auftrag oder andere Operation | Keine Vormerkung, kein Verbrauch. Falsche Identität und ein Worker als Freigabegeber wurden ebenso abgewiesen. |
| Revision gewechselt, alte Vorschau noch offen | Keine nachträgliche Freigabe der alten Ansicht und keine Nutzung eines zuvor erteilten alten Nachweises. |
| Ablauf exakt an der Frist oder Widerruf vorher | Keine Vormerkung und kein Verbrauch. |
| Zwei konkurrierende Aufrufe über getrennte SQLite-Verbindungen | Genau ein Verbrauch und genau eine Operation. Eine zweite Freigabe für dieselbe Operation erzeugte keinen zweiten Eintrag. |
| Tatsächlicher Kindprozess-Abbruch nach dem bedingten Update, vor Commit | SQLite verwirft den lokalen Freigabeverbrauch. Ein neuer Versuch erzeugt einen Eintrag. Ein weiterer frischer Prozess nach Commit kann die verbrauchte Freigabe nicht mehr nutzen. |

## Was ich für einen eigenen Orchestrator übernehmen würde

- **Zeigen, was wirklich ausgeführt werden soll.** Der Dialog rendert den gespeicherten Scope: Ziel, Inhalt, Wirkung und bei Bedarf einen Diff. Das Modell darf einen Entwurf vorschlagen, aber keine erfolgreiche Freigabe behaupten, speichern oder aus einer allgemeinen Gesprächsbestätigung ableiten. Im Produkt müssen Identität und Rollen aus dem tatsächlichen Authentifizierungskanal stammen. Die Rollen im Labor sind fest definierte Testidentitäten, keine Authentifizierung.
- **Fingerabdruck und Herkunft getrennt halten.** SHA-256 bindet die Bytes, authentifiziert aber keine Person. Die Freigabe muss aus einem geschützten Host-Kanal bzw. Store stammen. Bleiben die geprüften Bytes erhalten, muss kein Modell die Operation erneut formulieren. Müssen mehrere Systeme identisch serialisieren, reicht ein beliebiger JSON-Serializer nicht automatisch; ein Format wie [RFC 8785](https://www.rfc-editor.org/rfc/rfc8785) muss tatsächlich implementiert und gemeinsam getestet werden. Das Labor behauptet keine solche Interoperabilität.
- **Lokale Vormerkung ist kein externer Erfolg.** Der SQLite-Eintrag enthält den bestätigten Umfang und ist ein Arbeitsauftrag, kein Versand- oder Zustellnachweis. Ein Worker kann später Rechte, Status und Gültigkeit vor der Lieferung erneut prüfen. Eine Zustellung nach einem Timeout braucht einen [Idempotenzvertrag oder Abgleich](workflow-checkpoints.md#ausgeführtes-crash-labor-zwei-verschiedene-zusagen). Nach lokalem Commit, aber verlorener Antwort erst anhand der stabilen Operations-ID nachsehen, statt die Freigabe neu zu verbrauchen.
- **Den Widerruf verständlich machen.** Wird erst nach der Vormerkung widerrufen oder der Umfang geändert, gibt es im Labor keine Rücknahme der eingetragenen Operation. Ein Produkt braucht dafür eine eigene Stornierungsregel bis zur Zustellung. Nebenläufigkeit zwischen externem Aufruf und Widerruf lässt sich nicht durch SQLite allein atomar lösen.

Für den ersten Entwurf reicht ein Host, ein SQLite-Store und ein Test ohne Modell. Erst wenn die Negativtests bestehen, würde ich ein Modell anbinden. Hinweise aus der [Tool-Calling-Fallstudie](tool-calling-kleine-modelle.md#controller-vertrag-vorschlag-entscheidung-und-wirkung) werden dadurch zu überprüfbaren Anwendungsgrenzen.

## Primärquellen

- [Microsoft Learn: Transaktionen in Microsoft.Data.Sqlite](https://learn.microsoft.com/de-de/dotnet/standard/data/sqlite/transactions) und [SQLite: Transaktionen](https://sqlite.org/lang_transaction.html). Nicht verzögerte Schreibtransaktion, bedingtes Update und atomarer Commit sind hier der Mechanismus; kein Warten auf ein Modell innerhalb der Transaktion.
- [SQLite: Isolation](https://sqlite.org/isolation.html) und [SQLite: UPSERT](https://www.sqlite.org/lang_upsert.html). Ein aktiver Schreiber und ein Eindeutigkeitsconstraint helfen lokal, sind aber keine Garantie für einmalige HTTP-Wirkung.
- [NuGet: Microsoft.Data.Sqlite 10.0.15](https://www.nuget.org/packages/Microsoft.Data.Sqlite/10.0.15) und [RFC 8785: JSON Canonicalization Scheme](https://www.rfc-editor.org/rfc/rfc8785).

## Quellenprobe: Programmgenehmigung ist keine Einzelaktionsfreigabe

Stand 08.12.2026. **Quellenprüfung, nicht als laufende Installation getestet.** Open WebUI [v0.14.0](https://github.com/open-webui/open-webui/releases/tag/v0.14.0) führt Programmatic Tool Calling ein: Ein kurzer Python-Auftrag bündelt Toolaufrufe und reduziert die an das Modell zurückgereichte Ausgabe. Das ist etwa für mehrere lesende, anschließend lokal ausgewertete Ergebnisse nützlich. Sandbox, Tool-Sichtbarkeit und Freigabeumfang sind drei getrennte Eigenschaften.

Im gepinnten [Tool-Adapter](https://github.com/open-webui/open-webui/blob/f8e9e6cef585b4bb83029d717ac4bef47ddb2a28/backend/open_webui/tools/builtin.py#L808-L892) ist die zugängliche Menge auf registrierte Callable-Tools beschränkt; der Adapter reicht Aufrufe mit einem gesetzten Freigabevermerk an den normalen Dispatcher weiter. Der [Dispatcher](https://github.com/open-webui/open-webui/blob/f8e9e6cef585b4bb83029d717ac4bef47ddb2a28/backend/open_webui/utils/middleware.py#L3545-L3570) prüft die Freigabe über die gemeinsame Policy. Für den Modus **Ask** akzeptiert der [Policy-Zweig](https://github.com/open-webui/open-webui/blob/f8e9e6cef585b4bb83029d717ac4bef47ddb2a28/backend/open_webui/utils/tool_permissions.py#L116-L153) diesen Vermerk auch ohne vorherigen Einzel-Fingerprint. Die offizielle [Tool-Dokumentation](https://docs.openwebui.com/features/extensibility/plugin/tools/) beschreibt denselben Umfang ausdrücklich. Das ist dokumentiertes Verhalten, keine Umgehung: Die Freigabe gilt hier dem Programm, nicht einer separat angezeigten Operation mit endgültiger Nutzlast. Andere Modi nicht aus diesem Zweig ableiten.

**Konsequenz für ein eigenes System:** Lesende, auswertende Werkzeuge können gebündelt werden. Ein Connector mit Schreibwirkung prüft weiterhin Ziel, aktuellen Scope und eine aktionsgebundene Freigabe am Effektpunkt. Die Freigabe des Programms wird nicht als Freigabe eines später erst aus Toolergebnissen abgeleiteten Diffs oder Empfängers übernommen. Die Empfehlung entspricht dem [Handbuchkapitel 6.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/06_Berechtigungen.md); kein Handbuchfehler festgestellt.

**Kleine Testidee, nicht ausgeführt:** Eine synthetische Liste lesen und lokal filtern; das vorbereitete Ergebnis an einen zustandslosen Vorschlagsadapter geben. Anschließend eine vom Vorschlag abweichende Revision beim deterministischen Writer abweisen, obwohl der Lese-Batch zuvor genehmigt war. Orakel: Schreibzähler bleibt null; nach konkreter Freigabe des unveränderten Vorschlags genau ein Effekt. Livebetrieb, automatische Modi, Plattform-Sandbox und Lastverhalten sind damit nicht nachgewiesen. Vor eigener Weiterverteilung die [Lizenz am Tag](https://github.com/open-webui/open-webui/blob/f8e9e6cef585b4bb83029d717ac4bef47ddb2a28/LICENSE) prüfen; sie enthält eigene Branding-Bedingungen.
