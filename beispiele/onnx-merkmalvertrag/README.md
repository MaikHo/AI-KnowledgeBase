# ONNX-Labor: Gleicher Tensor, falsche Bedeutung

Ein synthetischer Graph multipliziert zwei unskalierte Merkmale mit festen Gewichten. Das Beispiel prüft die Übergabe an die native ONNX Runtime aus C#, nicht die Güte eines trainierten Modells. Die ONNX-Datei wird aus lesbarem Quelltext erzeugt und nicht eingecheckt.

Aus diesem Verzeichnis mit .NET 10 und Python 3.12:

```sh
python3 -m pip install --target .python-fixture -r requirements.txt
PYTHONPATH=.python-fixture python3 modell.py
dotnet restore --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all
dotnet run -c Release --no-restore > lauf.txt
cmp erwartet.txt lauf.txt
```

Der Python-Werkzeugsatz erzeugt nur das Modell; für die Ausführung braucht der .NET-Prozess kein Python. Die gepinnten Python-Versionen reproduzieren das geprüfte Linux-Setup; verfügbare Wheels auf anderen Plattformen wurden nicht geprüft.

Negativkontrolle: Nur die Reihenfolge der fachlichen Modellmetadaten ändern, Tensor und Rechengraph unverändert lassen. Der ONNX-Checker akzeptiert auch diese Datei. Die C#-Anwendung muss dagegen bereits beim Start mit `Fachlicher Modellvertrag` abbrechen:

```sh
PYTHONPATH=.python-fixture python3 modell.py --metadaten-vertauschen --output vertauscht.onnx
dotnet run -c Release --no-build -- vertauscht.onnx
```

Erwartete SHA-256 unter den dokumentierten Versuchsbedingungen:

- `fixture.onnx`: `b5ea9c7ba1c3bd8960e8717e4fa8bbb7b5e4da5a5aedb6b595a6682aea56bf1a`
- `erwartet.txt`: `7b32532934f9aae6ea00f0726c0a9142254f8405a18fd0cfe86514adb4c5c806`

[Auswertung und Architekturfolgen](../../wissen/dotnet/mlnet-klassifikation.md#praxisprobe-onnx-gültige-form-falsche-merkmalreihenfolge)
