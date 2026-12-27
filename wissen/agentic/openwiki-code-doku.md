---
title: "OpenWiki lokal: Codebelege, Aktualisierung und Schreibfläche"
kind: guide
updated: 2026-12-27
tags: [agentic, dokumentation, openwiki, eval, lokale-llms]
---

# OpenWiki lokal: Codebelege, Aktualisierung und Schreibfläche

OpenWiki kann Agentendokumentation neben dem Quellcode pflegen. Die wichtige Frage ist nicht, ob es Markdown schreibt, sondern ob alte Aussagen nach einer Änderung verschwinden, manuelle Doku unberührt bleibt und der tatsächliche Schreibumfang überprüfbar ist. [Praxisprüfung #9](https://github.com/MaikHo/AI-KnowledgeBase/issues/9).

## Erster ausgeführter Init-Lauf

**06.12.2026 · Linux x64/CPU.** npm-Paket `openwiki@0.9.0`, [Release b7027e3](https://github.com/langchain-ai/openwiki/releases/tag/v0.9.0), [MIT](https://github.com/langchain-ai/openwiki/blob/v0.9.0/LICENSE), Node 24.22.3. Abhängigkeiten installiert ohne globale Installation oder Paket-Lifecycle; das benötigte `better-sqlite3` 12.11.1 aus dem gelockten Paket mit den passenden Node-Headers separat lokal gebaut. Keine Coding-CLI-Integration oder externen Connectoren installiert, keine Tracing-Keys, Telemetrie deaktiviert.

Als OpenAI-kompatibler Endpoint diente [llama.cpp Build 13032](https://github.com/ggml-org/llama.cpp/releases/tag/b13032) mit [Unsloth Qwen3 1.7B Q4_K_M](https://huggingface.co/unsloth/Qwen3-1.7B-GGUF/tree/d7f544eead698dbd1f15126ef60b45a1e1933222), SHA-256 `b139949c5bd74937ad8ed8c8cf3d9ffb1e99c866c823204dc42c0d91fa181897`. Vier CPU-/Batch-Threads, ein Slot, Kontext 12288, Outputlimit 768, Reasoning aus, Temperatur 0, Seed 42. Runner und Endpoint liefen in einem eigenen Linux-Netznamespace, dessen einzige Schnittstelle `lo` war; Endpoint gebunden an `127.0.0.1`, Modell und Pakete vorher bezogen. Kein Zugriff auf Nutzerdaten oder externe Modellanbieter.

Synthetisches C#-Repo mit `QuoteRules.CalculateFee(int seats)`, definierter Ablehnung nichtpositiver Eingaben, fiktiver Gebühr 7 und einem manuell geschriebenen ADR. Der Testordner hatte keinen Remote. Aufruf: `openwiki code --init --print` mit Fokus auf die kleine Fixture; Rückmeldung nach **100,58 s, zehn lokalen Inferenzbearbeitungen am Server**: Exit 1, `Repository planning worker exited without submit_plan.` Der Server war erreichbar, aber die Wiki-Planung wurde nicht abgeschlossen. Keine Fachseiten, kein Claims-Vergleich, kein Nachweis zur Aktualisierung.

**Bereits beim fehlgeschlagenen Init beobachtet:** Das manuelle ADR blieb bytegleich, aber OpenWiki ergänzte das vorhandene `AGENTS.md` um einen verwalteten Abschnitt, schrieb Wiki-Laufmetadaten und erzeugte `.github/workflows/openwiki-update.yml` mit täglichem Trigger und Schreibrechten für Contents und Pull Requests. Die Workflow-Datei wurde nur im synthetischen Testrepo angelegt, weder gepusht noch ausgeführt. Initiierung ist also keine lesende Analyse und der Abbruch rollt angelegte Dateien nicht zurück. Diese Änderungen vor einer Übernahme getrennt vom generierten Markdown prüfen.

**Kein Produkturteil aus einem Lauf.** Fehlende Planabgabe belegt weder einen Netzwerkfehler noch allgemeine Unbrauchbarkeit. Die Baseline aus ADR plus exakter Quellcodesuche liefert die vorgegebenen Ist-Fakten bereits ohne Modell. Ein Vergleich von Pflegeaufwand und veralteten Claims ist erst nach einer erfolgreichen Init-/Update-Kette möglich. Quelle zur beabsichtigten Quellenbindung und No-op-Semantik: [OpenWiki README v0.9.0](https://github.com/langchain-ai/openwiki/blob/v0.9.0/README.md#keep-your-wiki-current). Der IDE-/Browser-Viewer und seine Abhängigkeiten waren nicht Teil dieses Tests.

## Zweites Lokalprofil und manuelle Baseline

**Zweites ausgeführtes Init:** frischer Git-Klon derselben synthetischen Ausgangsfixture, leeres separates Tool-Profil. Der Modellwechsel zu [Unsloth Qwen3 4B Instruct 2507 Q4_K_M](https://huggingface.co/unsloth/Qwen3-4B-Instruct-2507-GGUF/tree/a06e946bb6b655725eafa393f4a9745d460374c9), SHA-256 `3605803b982cb64aead44f6c1b2ae36e3acdb41d8e46c8a94c6533bc4c67e597`, ließ die Inferenz ebenfalls lokal starten. Server, CPU-Threads, Kontext und Outputlimit wie oben; separater Netzwerknamespace mit nur `lo`. Der Init war nach vier gestarteten Modellbearbeitungen immer noch in der Planungsphase und wurde nach **420 Sekunden CLI-Budget** beendet (Exit 124; insgesamt **434,94 s** einschließlich Serverstart und Stop). Die letzte Bearbeitung wurde abgebrochen. Keine Wiki-Fachseite und kein erfolgreiches Update oder No-op. Das ist ein Befund über dieses Budget und Profil, keine Aussage, dass das Modell mit mehr Zeit denselben Fehler wie 1.7B gezeigt hätte.

**Schreibfläche erneut beobachtet:** Auch beim abgebrochenen zweiten Lauf blieben `AGENTS.md`-Ergänzung, Workflow und Runmetadaten stehen. Das bereits vorhandene manuelle ADR blieb in beiden Versuchen bytegleich. Die [gepinnte Setup-Implementierung](https://github.com/langchain-ai/openwiki/blob/b7027e3299c666e426cf218b3412a05767f702b6/src/ingestion/code-mode.ts#L69-L118) erklärt den Befund: Bei der Initialisierung kann sie den Workflow erzeugen und den verwalteten Anweisungsblock aktualisieren, unabhängig vom fertigen Wiki. Kein Repo-Remote, kein CI-Workflow tatsächlich aktiviert.

**Manuelle Baseline ausgeführt:** In einem dritten, reinen Git-Klon fand `rg` die exakte Signatur `CalculateFee`, Eingabekontrolle und den konstanten Faktor im Quellcode. Nach dem Commit der Umbenennung fand es `CalculateSeatCharge`, keine alte Signatur und dieselbe Regel. Git meldete nur die geplante Änderung in der C#-Quelldatei; der manuelle ADR-Hash war vorher und nachher identisch. Für dieses kleine Repo reicht das zum Nachweis aus. Der redaktionelle Reviewaufwand wurde nicht in Personenminuten gemessen; ohne erzeugte Fachseite gibt es keinen fairen Leistungs- oder Qualitätsvergleich.

**Votum:** Kein Rollout auf bestehende Dokumentations- oder Coding-Repositories. Als nächstes nur mit einem verifiziert tool-call-fähigen lokalen Provider und ausreichend Laufbudget oder mit einer klar getrennten deterministischen Adapterprobe nachprüfen. Die Adapterprobe könnte Claim-Validierung und No-op-Verhalten isolieren, wäre aber kein Modellnachweis. Ein erfolgreicher Init ist Vorbedingung für die Prüfung nach der tatsächlichen Umbenennung. [#9](https://github.com/MaikHo/AI-KnowledgeBase/issues/9) bleibt dafür offen.

## Kontrollprobe ohne Modell: Wann wird ein Update übersprungen?

**Eigener separater Test, 06.12.2026:** Auf Linux x64 mit Node.js 24.22.3 habe ich vier `node:test`-Fälle direkt gegen `getUpdateNoopStatus` und `writeLastUpdateMetadata` aus dem veröffentlichten OpenWiki-Paket 0.9.0 ausgeführt. Pro Fall ein neues synthetisches Git-Repository mit C#-Quelle, manuellem ADR und von Hand gesetzter Wiki-Seite samt künstlichem Checkpoint. Der Prozess lief mit leerer Umgebung bis auf lokale Laufzeitpfade, eigenem Home und nur der Loopback-Schnittstelle im Netznamespace; kein Modell und kein Serverprozess. **4/4 bestanden.** Vergleichbare upstream Fixtures stehen in [update-noop.test.ts](https://github.com/langchain-ai/openwiki/blob/b7027e3299c666e426cf218b3412a05767f702b6/test/agent/update-noop.test.ts#L56-L213).

| Änderung seit dem künstlichen Checkpoint | Beobachtung |
|---|---|
| Keine; Anfrage `en-GB` statt vorher `en` | `shouldSkip: true`, Wiki und ADR bytegleich. |
| Commit benennt das C#-Symbol um | `shouldSkip: false`, Grund `git head changed`; die alte Aussage bleibt ohne eigentliche Aktualisierung in der Wiki-Fixture. |
| Keine Quelländerung; Ausgabe explizit auf `de` umgestellt | `shouldSkip: false`, Grund `output language changed`. |
| Nur Laufmetadaten über die Paketfunktion von Init auf Update fortgeschrieben | Checkpoint-SHA gleich, Metadaten geändert, fachliches Markdown bytegleich. |

**Ableitung:** Änderungsdetektion, Aktualisierung fachlicher Aussagen und Änderung von Betriebsmetadaten sind drei verschiedene Prüfpunkte. Wer „kein unnötiger Diff“ abnimmt, sollte Markdown und Claim-Sidecars gesondert vergleichen und erwartete Metadatenänderungen nicht als neuen Inhalt zählen. Die Probe erklärt die Vorentscheidung; sie ist weder ein CLI- oder Modellnachweis noch ein Nachweis, dass eine aktualisierte Fachseite den alten Symbolbezug entfernt. Genau dieser Ende-zu-Ende-Nachweis bleibt offen.

## Adapterprobe 0.10.0: Welche lokale Adresse erhält die Anfrage?

**Eigener Test am 19.12.2026, kein Modelllauf.** OpenWiki 0.10.0 am [gepinnten Quellcommit](https://github.com/langchain-ai/openwiki/tree/c25e4ad06bded72ab273fb2d9934e00472e5fe1d), Linux und Node.js 24.24.0. Der Test hat den tatsächlichen OpenAI-kompatiblen Modelladapter erzeugt und mit einem selbst gestarteten HTTP-Testserver auf `127.0.0.1` verbunden. Die Prozessumgebung enthielt nur Testwerte; es gab keine echten Zugangsdaten. Der Testserver lieferte eine vorher festgelegte Chat-Completions-Antwort, keine Inferenz.

| Prüfpunkt | Beobachtung |
| --- | --- |
| Der Prozess setzt eine andere Basis-URL als die gespeicherte Konfiguration. | Eine POST-Anfrage erreichte `/process/v1/chat/completions`, nicht die gespeicherte Route. Der Adapter las die feste Antwort. |
| Die Prozessvorgabe fehlt und die Datei wird erneut geladen. | Eine POST-Anfrage erreichte `/saved/v1/chat/completions` am selben lokalen Testserver. |
| Der lokale Testserver lehnt eine Anfrage mit HTTP 400 ab. | Eine weitere Anfrage ging an denselben Pfad. Der Fehler kam zurück; in diesem Test mit null konfigurierten Wiederholungen wurde keine Ausweichroute beobachtet. |
| Der Telemetrie-Schalter ist aus. | Der separat aufgerufene Telemetriepfad lieferte die lokale Datei `disabled: true, sent: false`. Die Probe erfasste dabei keinen zusätzlichen Node-Socket-Versuch. |

Die drei HTTP-Anfragen erreichten den Testserver. Die Probe erfasste dafür zwei Node-Socket-Verbindungsversuche, beide zum erwarteten Loopback-Port. Eine Negativkontrolle mit einem Nicht-Loopback-Ziel wurde **vor** dem ursprünglichen Socket-Aufruf durch den Prüfcode abgewiesen. Das ist eine Kontrolle der instrumentierten Node-Sockets dieses Prozesses, keine Betriebssystem-Sperre und keine Garantie für andere Bibliotheken, Subprozesse oder einen vollständigen OpenWiki-Lauf. Die [Umgebungsauflösung](https://github.com/langchain-ai/openwiki/blob/c25e4ad06bded72ab273fb2d9934e00472e5fe1d/src/config/env.ts#L289-L308), [Modelladapter-Erzeugung](https://github.com/langchain-ai/openwiki/blob/c25e4ad06bded72ab273fb2d9934e00472e5fe1d/src/agent/index.ts#L1332-L1397) und der [Telemetriepfad](https://github.com/langchain-ai/openwiki/blob/c25e4ad06bded72ab273fb2d9934e00472e5fe1d/src/telemetry/senders.ts#L135-L161) erklären die beobachteten Grenzen.

**Für die Abnahme:** Nicht nur die gespeicherte Adresse notieren, sondern die tatsächlich erreichte Route am Empfänger prüfen. Modellverkehr und Telemetrie getrennt beobachten; wenn nur Loopback zulässig ist, die Netzgrenze außerhalb des Tools durchsetzen. Der Test belegt weder Modellqualität noch einen vollständigen Init, ein Rename-Update oder einen No-op danach. [Issue #9](https://github.com/MaikHo/AI-KnowledgeBase/issues/9) bleibt für diese Kette offen.

## No-op-Probe 0.10.0: Keine Modellarbeit heißt nicht kein Git-Diff

**Eigener Test am 19.12.2026.** Unter Linux mit Node.js 24.24.0 habe ich `beginRepositoryRun` aus [OpenWiki 0.10.0](https://github.com/langchain-ai/openwiki/blob/c25e4ad06bded72ab273fb2d9934e00472e5fe1d/src/generation/repository-run.ts#L475-L545) an drei synthetischen Git-Repositories aufgerufen. Jedes enthielt eine C#-Methode, ein manuelles ADR und eine vorbereitete Wiki-Seite. Die Probe startete weder einen Modelladapter noch die CLI; Verbindungsversuche über den instrumentierten Node-Socket wurden verboten und es gab keinen Versuch.

| Eingabe | Beobachtung |
| --- | --- |
| Keine Quelländerung, zwei Aufrufe | Beide lieferten `noop`. Wiki-Seite und ADR blieben bytegleich. Git meldete trotzdem `.last-update.json` und ein neu erzeugtes `.page-manifest.json`. |
| Commit benennt `ComputeTotal` in `CalculateTotal` um | Der Vorabcheck meldete `git head changed`; der Lauf ging in die Planung. Die alte Aussage stand vor der Generierung noch im Wiki. Das ADR blieb bytegleich. |
| Sauberer Git-Status, aber veralteter Quellenbeleg | Der reine Git-Vorabcheck hätte übersprungen; der echte Start erkannte den veralteten Claim und ging in die Planung. Das ADR blieb bytegleich. |

**Prüfregel:** Auf leeren fachlichen Diff prüfen, nicht auf vollkommen leeres `git status`. Markdown, Claim-Belege, Manifest und Laufmetadaten getrennt vergleichen. Ein unveränderter Git-Stand beweist nicht, dass die referenzierten Belege noch stimmen. Die Probe belegt weder eine erfolgreiche Wiki-Generierung noch, dass das Modell nach einer Umbenennung veraltete Aussagen entfernt. Dafür bleibt [Issue #9](https://github.com/MaikHo/AI-KnowledgeBase/issues/9) offen.

### Arbeitsbaumprobe: Ein gleichbleibender Commit kann trotzdem Modellarbeit anstoßen

**Eigener Test am 19.12.2026:** Derselbe gepinnte OpenWiki-Stand 0.10.0, Node.js 24.24.0 und vier voneinander getrennte synthetische C#-Git-Repositories. In allen vier Fällen blieb der Git-Head unverändert. Geprüft wurde der tatsächliche Start der Aktualisierung, nicht nur der Git-Vorabcheck. Die Wiki-Seite und das manuelle ADR blieben in allen Fällen bytegleich.

| Änderung ohne Commit | Ergebnis beim Start |
| --- | --- |
| Vorhandene C#-Datei geändert, noch nicht für einen Commit vorgemerkt | `active`, Vorabcheck: `worktree has changes`. |
| Dieselbe Änderung mit `git add` vorgemerkt | `active`, derselbe Grund. |
| Neue, nicht von Git erfasste C#-Datei unter `src/` | `active`, derselbe Grund. |
| Bereits versionierte Testnotiz unter `scratch/` geändert und vorgemerkt; der Ordner steht in `.openwikiignore` | `noop`, obwohl Git weiterhin die vorgemerkte Änderung meldet. |

Der [Git-Vorabcheck](https://github.com/langchain-ai/openwiki/blob/c25e4ad06bded72ab273fb2d9934e00472e5fe1d/src/agent/utils.ts#L149-L178) prüft sichtbare Änderungen im Arbeitsbaum und im Git-Index, bevor er den früheren Git-Head vergleicht. `active` bedeutet hier, dass der Start in die Planung ging; in der Probe wurden weder die CLI noch ein Modell gestartet. Die instrumentierten Node-Sockets zeichneten keinen Verbindungsversuch auf. Der ignorierte Testordner ist ein belegter Filterfall, keine Zusage, dass eine Ignore-Datei Vertraulichkeit durchsetzt oder alle Git-Fälle gleich behandelt werden.

**Für die eigene Abnahme:** Wenn Dokumentation nur aus einem freigegebenen Commit entstehen soll, den Lauf in einem separaten, sauberen Checkout dieses Commits starten. Den Checkout und seinen Status prüfen, nicht nur die SHA notieren. Das ist eine Betriebsregel für den eigenen Aufruf, kein Beleg für eine bereits vorhandene Schutzschicht oder erfolgreiche Wiki-Generierung.

### Belegprüfung und sichtbarer Artikel sind getrennte Abnahmeschritte

**Eigener Komponententest am 19.12.2026, OpenWiki 0.10.0:** In einem synthetischen C#-Repo wurde `OldCounter` in `NewCounter` umbenannt. Der [Seitenabgleich](https://github.com/langchain-ai/openwiki/blob/c25e4ad06bded72ab273fb2d9934e00472e5fe1d/src/generation/page-jobs.ts#L413-L532) akzeptierte weder das Auslassen des offenen Claims noch die bloße Bestätigung seines alten, nicht mehr auflösbaren Belegs. Der gespeicherte Sidecar blieb in beiden Fällen unverändert.

Mit einem im Test ausdrücklich vorgegebenen neuen Pfad blieb dieselbe Claim-ID erhalten und verwies auf `NewCounter`. Ein unabhängiger Claim und das manuelle ADR blieben unverändert. Die [Claim-Finalisierung](https://github.com/langchain-ai/openwiki/blob/c25e4ad06bded72ab273fb2d9934e00472e5fe1d/src/claims/brains/code/session.ts#L301-L340) revalidierte die Belege und speicherte den Hash der vorhandenen Seitenbytes. Der nächste Belegcheck meldete keinen Fehler. Der absichtlich unverändert gelassene sichtbare Text nannte aber weiterhin `OldCounter`. Ein übereinstimmender Hash sagt nur, dass die geprüften Textbytes dieselben sind; er belegt nicht, dass die Aussage im Text zum Claim passt.

**Für die eigene Abnahme:** Bei einer Umbenennung getrennt prüfen: Alter Beleg nicht mehr gültig, neuer Beleg tatsächlich auflösbar, sichtbarer Text nennt das richtige Symbol, unbeteiligte Inhalte bleiben unverändert. [Prüfnachweis und Grenzen](https://github.com/MaikHo/AI-KnowledgeBase/issues/9#issuecomment-7867279320): Node 24.24.0, kein CLI- oder Modelllauf. Der Test gab den Ersatzpfad vor und belegt weder automatische Belegsuche noch das Ergebnis eines vollständigen OpenWiki-Updates.


## Retrieval-Probe 0.11.0: Ein lesbarer Wiki-Treffer ist noch kein aktueller Quellbeleg

**Eigener Komponententest, 25.12.2026.** [OpenWiki 0.11.0](https://github.com/langchain-ai/openwiki/tree/777fd9f70eb0aa11ffaee519167b99a3d2d34419), Node 24.24.0, Linux x64; vier minimale npm-Abhängigkeiten versions- und integritätsgleich zum ursprünglichen Lockfile. Zweimal den tatsächlichen Retrieval-Code mit einem jeweils frischen synthetischen C#-Git-Repo ausgeführt. Die Wiki-Seite und ihr Claim-Sidecar wurden von Hand vorbereitet, nicht von einem Modell generiert. Der manuelle ADR liegt neben dem konfigurierten generierten Verzeichnis `docs/generated-wiki/`.

| Prüfschritt | Beobachtung |
| --- | --- |
| Vor Umbenennung | Suche nach `OldLimit` findet den Abschnitt. Der lesbare Abschnitt und Claim nennen `OldLimit`, die nachgewiesene Quelldatei existiert, der gespeicherte Digest entspricht ihren ursprünglichen Bytes. |
| Linearer Git-Commit | `OldLimit.cs` ist entfernt; `NewLimit.cs` enthält den neuen Symbolnamen und einen anderen Wert bzw. Digest. |
| Abruf nach Umbenennung, ohne Wiki-Update | Suche, Abschnittstext und gespeicherte Provenienz liefern exakt dieselbe Antwort wie davor, obwohl der alte Quellpfad fehlt. |
| Unbeteiligte Dateien | Das manuelle ADR und die vorbereitete Wiki-Seite bleiben bytegleich; Git-Status nach dem Commit sauber. |

Der [Retrieval-Quellpfad](https://github.com/langchain-ai/openwiki/blob/777fd9f70eb0aa11ffaee519167b99a3d2d34419/src/retrieval/wiki.ts#L545-L565) durchsucht vorhandene Wiki-Seiten; [readPageProvenance](https://github.com/langchain-ai/openwiki/blob/777fd9f70eb0aa11ffaee519167b99a3d2d34419/src/retrieval/wiki.ts#L748-L795) liest die gespeicherten Angaben. Ein Treffer oder ein lesbarer Abschnitt bestätigt damit nicht, dass die referenzierte Quelle in der aktuellen Revision noch vorhanden ist oder die Aussage noch trägt. Für die spätere Modellabnahme getrennt nachweisen: alte Referenz und altes Symbol entfernt, neuer Claim und sichtbarer Text gegen neue Quelle geprüft, unveränderter ADR, anschließend kein fachlicher No-op-Diff.

**Nachvollziehen:** [Vollständige synthetische Probe, Startbefehl und gelockte Abhängigkeiten](../../beispiele/openwiki-retrieval-beleg/README.md). Zwei Läufe mit identischer fachlicher Ausgabe; kein Anbieteraufruf, kein Modell, kein OpenWiki-Init oder Update. Instrumentierte Node-Sockets und Fetch ohne Verbindungsversuch; das ist keine Betriebssystem-Netzsperre. Diese Probe testet die Lesegrenze und ist ausdrücklich **kein Nachweis** eines erfolgreichen Rename-Updates. [#9](https://github.com/MaikHo/AI-KnowledgeBase/issues/9) bleibt für den vollständigen lokalen Modelllauf offen.


## Realer 14B-Lauf: Erreichbarkeit, Kontext und Auftragsabschluss sind getrennte Nachweise

**Eigener CLI-Versuch am 26.12.2026.** [OpenWiki 0.11.0 (MIT)](https://github.com/langchain-ai/openwiki/tree/777fd9f70eb0aa11ffaee519167b99a3d2d34419), Node 24.24.0, [Ollama 0.40.25](https://github.com/ollama/ollama/releases/tag/v0.40.25), Qwen2.5 14B Instruct Q3_K_M (7.339.204.448 Byte Gewichte, SHA-256 `ab276aaec8a716b37167d63977c10db5e29807e6a2a8b9ebfa3ba8bb20602796`). Linux CPU, 9,7 GiB RAM, ein Modell-Slot, privater synthetischer C#-Git-Checkout (`ShipmentPolicy.CanShip`, Grenze zwölf, manuelles ADR). CLI `openwiki code --init --print`; OpenAI-kompatibler Endpoint `http://127.0.0.1:11445/v1`, Ollama ohne Cloud, Runner offline, leeres separates Tool-Profil ohne optionale Connector-Konfiguration, keine Cloud-Anmeldung. Die instrumentierten Node-Sockets durften nur den numerischen Loopback-Modellport kontaktieren. Das ist keine Betriebssystem-Netzisolation.

| Konfiguration beziehungsweise Schritt | Tatsächlicher Befund |
| --- | --- |
| 8192 Kontext, Standard-KV-Cache | Zwei HTTP 500 beim Laden des Modell-Runners; Prozess endete mit `signal: killed`. Kein Kernel-OOM-Nachweis. |
| 4096 Kontext, quantisierter KV-Cache `q8_0`, Flash Attention | Runner geladen (7,4 GiB laut Ollama), zwei echte Chat-Completions-POSTs HTTP 200: 4:20 min und 3:00 min. Erster Prompt 2322 Token, 519 generierte Token; zweiter 1175 neu berechnete Prompttoken nach Cache-Wiederverwendung, 403 generierte Token. Beide ohne protokollierte Kürzung. |
| Dritter Request (3983 Prompttoken) | Tatsächlicher Runner-Kontextshift: 2045 Token verworfen; HTTP 500 nach 5:00 min und Runner-Flag `truncated=1`. Die genaue Ursache der 5-Minuten-Grenze ist nicht belegt. |
| Vierter Request / Gesamtgrenze | Bei 900 s begrenztem CLI-Lauf abgebrochen, Exit 124. Ollama/Runner anschließend beendet. |

**Abnahme und Kosten des Fehlers:** Die zwei HTTP-200-Antworten waren echte Inferenz, aber `.run.json` blieb in `planning`. Es gab keine generierte Wiki-Fachseite und keinen Init-Abschluss. Der manuelle ADR, README und C#-Code waren im Git-Diff unverändert; die CLI hatte jedoch `AGENTS.md`, `.github/workflows/openwiki-update.yml` und Wiki-Laufmetadaten angelegt, ohne den Workflow auszuführen oder zu veröffentlichen. Die unabhängige exakte Code-Suche fand Regel und Symbol im Checkout ohne Modell; kein fairer Vergleich des Pflege- oder Reviewaufwands möglich, kein Rename-/Update-/No-op-Nachweis.

**Praktische Folgerung:** Lokale Inferenz zuerst am realen Empfänger nachweisen. Dann Inputbudget, tatsächliche Slot-Kontextgröße, Kontextshift/Abbruch, Modellrunden und abgeschlossene Arbeitsphasen separat protokollieren. Ein kleineres Kontextfenster kann einen Runner ladbar machen, gleichzeitig aber den Auftrag durch verworfenen Kontext erschweren. Beim nächsten begrenzten Versuch Streaming und ein tragfähiges Kontext-/Latenzprofil prüfen; nicht dieselbe fehlgeschlagene Konfiguration ohne neuen Grund wiederholen. Die gemessenen Zeiten gelten nur für diesen CPU-Versuch; keine Aussage über schnellere Hardware, andere Modelle oder generelle OpenWiki-Qualität.

[Konkretes Prüfprotokoll und Status der vier Kriterien in #9](https://github.com/MaikHo/AI-KnowledgeBase/issues/9#issuecomment-8098554828) · [OpenWiki: lokale OpenAI-kompatible Endpoints und Eingabe-Budget](https://github.com/langchain-ai/openwiki/blob/777fd9f70eb0aa11ffaee519167b99a3d2d34419/README.md#model-providers). Der vollständige Init-Rename-Update-No-op-Versuch bleibt offen.

### Warum das Inputbudget keine harte Kontextgrenze ist

**Quellenprüfung am 27.12.2026, 0.11.0:** Die [Budgetlogik im Repository-Runner](https://github.com/langchain-ai/openwiki/blob/777fd9f70eb0aa11ffaee519167b99a3d2d34419/src/agent/repository-runner.ts#L336-L512) ist in der tatsächlich getesteten Version und im [später geprüften Main-Commit](https://github.com/langchain-ai/openwiki/blob/a4c3d673659239fa8a77f7022b3bd153d7e712b5/src/agent/repository-runner.ts#L336-L512) bytegleich (Git-Blob `7de661c4b38af57ee9741c066adfb400ebeb3c1a`). Ohne `OPENWIKI_MAX_INPUT_TOKENS` wird die Begrenzung nicht eingeschaltet. Mit der Einstellung schätzt sie vier Zeichen pro Token; bei Überschreitung kürzt sie ältere, mehr als 2.000 Zeichen lange Tool-Ergebnisse auf die ersten 2.000 Zeichen plus Auslassungshinweis. Systemprompt und Tool-Argumente zählen in die Schätzung, werden aber auf diesem Pfad nicht gekürzt. Ergebnisse der aktuellen Tool-Runde bleiben vollständig. Der gespeicherte Agentenzustand enthält weiterhin die ungekürzten Ergebnisse.

**Folgerung aus dem Code, kein Modelltest:** Bei einem Budget von 2.048 Tokens beträgt die interne Zeichenschwelle 8.192. Ein aktuelles Tool-Ergebnis mit 9.000 Zeichen allein liegt darüber und ist auf diesem Pfad nicht kürzbar. Auch viele kurze alte Ergebnisse können das Budget überschreiten. Sind keine kürzbaren älteren Ergebnisse mehr vorhanden, wird das verbleibende Transkript dennoch an den Provider übergeben. Weder das Erreichen der halben Zielschwelle noch ein passender Kontext beim Modell sind garantiert; die Zeichenrechnung ist kein echter Tokenizer.

Für einen erneuten lokalen Versuch daher getrennt einstellen und messen: tatsächlich verfügbarer Modellkontext, ausreichende Reserve für Antwort und Protokollrahmen, Größe einzelner Tool-Ergebnisse, Kontextverschiebungen sowie abgeschlossene Arbeitsphasen. Die [optionale Streaming-Einstellung](https://github.com/langchain-ai/openwiki/blob/777fd9f70eb0aa11ffaee519167b99a3d2d34419/README.md#model-providers) beeinflusst den Transport, nicht die Kontextkapazität. Damit ist eine konkrete Grenze für die nächste Versuchsplanung belegt; sie ersetzt weder einen neuen Init-Lauf noch die offenen Rename-/Update-/No-op-Nachweise aus #9.
