# Abbruchannahme, Aufräumphase und Ruhe getrennt testen

Zwei absichtlich kleine, eigene synthetische Host-Orakel (.NET 10 und Python 3.12). Es handelt sich nicht um OpenCode-Code, eine OpenCode-API oder ein CLI-Experiment. Keine Netzwerkverbindung, keine Modelle, keine Tools und keine externen Seiteneffekte. Die beiden Programme benutzen kontrollierte asynchrone Ereignisse bzw. TaskCompletionSource statt Zeitverzögerungen. Die fünf Sekunden sind nur eine Abbruchgrenze für einen fehlerhaften Test, keine gemessene Latenz.

Vom Repository-Hauptverzeichnis aus:

```sh
python3 beispiele/session-settlement/stop-ack/probe.py
dotnet run --project beispiele/session-settlement/stop-ack/csharp -c Release
```

Die vorab festgelegten Orakel: Der erste Interrupt gibt eine Annahme zurück, bevor die blockierte Aufräumphase beendet ist. Ein separates terminales Future/Task wird beim Ende des ersten Runs als abgebrochen markiert. Der erfolgreiche `idle`-Waiter stellt nur die Ruhe der Test-Fixture fest. Eine vor der Unterbrechung registrierte Wake-Anforderung wird gelöscht; eine danach während der Cleanup-Phase registrierte führt nach Freigabe der Cleanup-Barriere zu einem zweiten Drain. Der Waiter bleibt dann offen, bis auch der zweite Drain freigegeben ist. Ein erneut eintreffender Stop löscht die neue Wake-Anforderung, obwohl er keinen zweiten Interrupt annimmt. Vier getrennte Fälle, keine Thread-/Prozessübergreifende oder persistente Implementierung. Die Booleschen Daten werden nur in den vorgegebenen, über Gates synchronisierten Schritten gelesen/geschrieben; keine allgemeine Queue-Implementierung verwenden.

Python 3.12.16 und .NET SDK 10.0.404 / Runtime 10.0.15 unter Linux x64; vier Fälle je zwei Läufe bytegleich zu [expected.txt](expected.txt), SHA-256 `18bd2b68f8d94e759560a36670cc74c0cf2d37f0b639ae1d7ee932faafd36232`. C# benötigt nur das .NET-Framework, Python nur die Standardbibliothek. Die tatsächliche OpenCode-2.6.7-Quellprüfung und ihr Geltungsbereich stehen im [Artikel](../../../wissen/agentic/coding-harness-erinnerung-nachweis-freigabe.md#opencode-267-interrupt-ist-noch-kein-ende). Keine Aussage über die Reihenfolge anderer Ereignisse, einen echten Prozessabbruch, mehrere Server, SQLite-Transaktionen, `resume=true`, aktiven Shell-Job oder reale Ressourcenfreigabe.
