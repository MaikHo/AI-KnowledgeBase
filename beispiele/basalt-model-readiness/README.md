# Synthetische Modellstatus-Probe für Basalt

Kleiner gemeinsamer Prüfsatz mit zwölf **künstlichen** Fällen; kein Client für produktive Modellserver. Die Eingaben sind ein abstrahierter HTTP-Status, die gelesene Modellliste, die Ziel-ID und der globale Startzustand. `startup_state` ist absichtlich kein Entscheidungsparameter: Ein global abgeschlossener Start beweist nicht, dass die gewählte Modell-ID erfolgreich ist. Es wird keine andere Modell-ID als Ersatz gewählt.

Vom Repository-Stamm mit Python 3.12 und .NET 10:

```sh
python3 beispiele/basalt-model-readiness/probe.py
dotnet run --project beispiele/basalt-model-readiness/csharp -- beispiele/basalt-model-readiness/cases.json
```

Beide Läufe müssen dieselben zwölf Zeilen ausgeben; Abweichung wirft eine Ausnahme. `warm_candidate`, `cold_candidate` und `asleep_candidate` sind Beobachtungen, keine Zusage freier Slots, eines erfolgreichen Lade-/Wake-Schritts oder eines fachlichen Antworterfolgs. Die Scanner erwarten strukturell wohlgeformte synthetische Fixtures; dies ist keine allgemeine JSON-Schema- oder HTTP-Validierung. Kein tatsächlicher Basalt-, Modell-, GPU-, HTTP-, Authentisierungs- oder Lasttest. Keine Modellauswahl, kein Installieren, keine fremden Daten.

Quellen: Basalt v0.12.0, Commit `09a63c28966a905ba28752d74fd99a7ce970c961`: [Router](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/serve/router.py#L239-L265), [Service-Modellzeile](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/serve/service_core.py#L208-L229), [Startregistrierung](https://github.com/jesdga95/basalt/blob/09a63c28966a905ba28752d74fd99a7ce970c961/serve/startup.py#L149-L168). Eigener MIT-Code gemäß Repository-Lizenz, keine Upstream-Dateien übernommen.
