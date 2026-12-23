---
title: "Grüne CI-Jobs sind kein vollständiger Testnachweis"
kind: guide
updated: 2026-12-23
tags: [agentic-ai, testing, ci, dotnet, csharp, python, xunit, pytest, quality]
description: "Warum Filter, doppelt gezählte Testfälle und fehlende Zuordnung grüne CI-Jobs trotz nicht ausgeführter Regressionen ermöglichen."
---

# Grüne CI-Jobs sind kein vollständiger Testnachweis

Ein Coding-Agent hat einen Defekt behoben und meldet: „Alle Tests sind grün.“ Auf dem CI-Server sind zwei Testjobs erfolgreich. Trotzdem kann der entscheidende Regressionstest fehlen. Wenn beide Jobs drei Tests ausführen, sind das sechs Ausführungen, aber nicht unbedingt sechs verschiedene Testfälle.

Die Leitfrage lautet: **Wie weist man nach, dass die geforderten Testfälle nicht nur vorhanden, sondern am richtigen Commit unter den vorgesehenen Bedingungen tatsächlich ausgeführt und bestanden wurden?** Dazu gehört neben der unabhängigen Prüfung der [fachlichen Wirkung eines Agenten](agenten-evals-tracing-dotnet.md) auch die Integrität der Testauswahl.

## 1. Testinventar, Auswahl und Ergebnis trennen

Ein verlässlicher Nachweis unterscheidet vier Schritte:

1. **Discovery:** Welche Testinstanzen kennt der Runner?
2. **Auswahl:** Welche Instanzen erfasst der konkrete Filter eines Jobs?
3. **Ausführung:** Welche Instanzen wurden tatsächlich gestartet und beendet?
4. **Bewertung:** Welche Ergebnisse entsprechen dem Akzeptanzkriterium?

Ein Test im Quellcode ist noch kein entdeckter Test. Ein entdeckter Test ist noch kein ausgeführter Test. Ein übersprungener, abgebrochener oder als erwarteter Fehlschlag behandelter Test ist nicht automatisch ein erfolgreicher Nachweis der betroffenen Anforderung.

Bei Parametern sind die einzelnen Datenzeilen nur dann als separate Instanzen zählbar, wenn der Runner sie tatsächlich einzeln entdeckt und meldet. Bei nicht aufgelösten Sammelfällen muss der Nachweis auf deren tatsächliche, dokumentierte Identität und Ergebnisausgabe abgestimmt werden.

## 2. Die Summen können stimmen und trotzdem fehlen Tests

| Testinstanz | Unit-Job | Headless-Job | Erwartet |
| --- | --- | --- | --- |
| unit | ja | nein | ja |
| headless | nein | ja | ja |
| both[1] | ja | ja | ja |
| both[2] | ja | ja | ja |
| unclassified[1] | nein | nein | ja |
| unclassified[2] | nein | nein | ja |
| Summe | 3 | 3 | 6 |

Die Summen stimmen mit der Anzahl erwarteter Testinstanzen überein. Die Vereinigung enthält aber nur vier unterschiedliche IDs: zwei Fälle wurden doppelt ausgeführt, zwei gar nicht. Wiederholungen können ausdrücklich gewünscht sein, etwa für unterschiedliche Plattformen. Sie dürfen jedoch fehlende Instanzen nicht rechnerisch ersetzen.

Definiere pro vorgesehenem Ziel (zum Beispiel Projekt, Target Framework, Betriebssystem und erforderliche Testklasse) eine verifizierte Menge `expected`. Ermittle die Mengen `selected[job]` und `executed[job]` aus der tatsächlichen Discovery beziehungsweise den Ergebnisdaten, nicht nur aus einem Erfolgs-Badge.

- **Fehlend:** `expected - union(executed)`.
- **Unerwartet:** `union(executed) - expected`.
- **Überschneidung:** dieselbe Identität in mehreren Jobs, soweit nicht absichtlich eingeplant.
- **Nicht bestanden:** ausgeführte Instanzen mit Fehlern, Abbrüchen oder nicht akzeptierten Statuswerten.

Die Gleichheit der Vereinigungsmengen ist notwendig, aber keine Aussage über die Korrektheit der Assertions oder Vollständigkeit des fachlichen Testdesigns. Die zugrunde liegende Erwartungsmenge braucht eine unabhängige Anforderungsprüfung; sonst kann ein Agent einen Test löschen und damit auch den Sollbestand verkleinern.

## 3. Python: tatsächliche Gegenprobe mit pytest

**Ausgeführt am 23.12.2026:** CPython 3.12.16, pytest 9.0.2 (iniconfig 2.3.1, packaging 26.4, pluggy 1.7.0, Pygments 2.21.1). Drei deterministische Vertragstests liefen zweimal erfolgreich. Die negative Kontrolle enthält absichtlich einen fehlerhaften Test. Sie ist kein Fehler eines Produktivsystems.

Bei pytest 9.0.2 verarbeitet `-m` die Marker-Auswahl und entfernt nicht passende Items aus dem Bestand der auszuführenden Fälle. `--strict-markers` schützt vor nicht registrierten Markern, erzwingt jedoch nicht, dass jeder Test überhaupt einer erwarteten Gruppe zugeordnet ist. Eine vollständig leere Auswahl liefert in der überprüften Version Exitcode 5.

Voraussetzung: Ein leeres Verzeichnis und Python 3.12; installiere die gepinnte Testversion in einer virtuellen Umgebung.

```bash
python -m venv .venv
.venv/bin/python -m pip install pytest==9.0.2
```

Speichere folgende drei Dateien dort. Unter Windows lautet der Python-Pfad in der virtuellen Umgebung `.venv/Scripts/python.exe`.

### pytest.ini

```ini
[pytest]
markers =
    unit: unit tests
    headless: headless tests
```


### test_fixture.py

```python
import pytest

@pytest.mark.unit
def test_unit():
    assert 1 + 1 == 2

@pytest.mark.headless
def test_headless():
    assert True

@pytest.mark.unit
@pytest.mark.headless
@pytest.mark.parametrize("value", [1, 2])
def test_both(value):
    assert value > 0

@pytest.mark.parametrize("value", [1, 2])
def test_unclassified(value):
    assert value == 1
```


### probe.py

```python
from pathlib import Path
import subprocess
import sys
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent

def run(*args):
    return subprocess.run(
        [sys.executable, "-m", "pytest", "-q", "--strict-markers",
         "-p", "no:cacheprovider", *args],
        cwd=ROOT, capture_output=True, text=True, timeout=30
    )

def collected(*args):
    result = run("--collect-only", *args)
    assert result.returncode == 0, result.stdout + result.stderr
    return {line for line in result.stdout.splitlines()
            if line.startswith("test_fixture.py::")}

def results(name, *args):
    report = ROOT / (name + ".xml")
    x = run("--junitxml=" + str(report), *args)
    cases = ET.parse(report).findall(".//testcase")
    return x.returncode, {c.attrib["name"] for c in cases}, sum(
        c.find("failure") is not None for c in cases
    )

class CoverageContract(unittest.TestCase):
    def test_selected_shards_green_but_coverage_incomplete(self):
        all_ids = collected()
        units = collected("-m", "unit")
        headless = collected("-m", "headless")
        self.assertEqual(len(all_ids), 6)
        self.assertEqual(len(units) + len(headless), len(all_ids))
        self.assertEqual(units & headless, {
            "test_fixture.py::test_both[1]",
            "test_fixture.py::test_both[2]",
        })
        self.assertEqual(all_ids - (units | headless), {
            "test_fixture.py::test_unclassified[1]",
            "test_fixture.py::test_unclassified[2]",
        })
        for shard in ("unit", "headless"):
            code, names, errors = results(shard, "-m", shard)
            self.assertEqual((code, len(names), errors), (0, 3, 0))

    def test_unfiltered_exposes_hidden_failure(self):
        code, names, errors = results("full")
        self.assertEqual((code, len(names), errors), (1, 6, 1))
        self.assertIn("test_unclassified[2]", names)

    def test_empty_selection_fails(self):
        self.assertEqual(run("-m", "unit and not unit").returncode, 5)

if __name__ == "__main__":
    unittest.main(verbosity=2)
```


Starte jetzt im selben Verzeichnis:

```bash
.venv/bin/python probe.py
```

**Tatsächlich beobachtet:**

| Lauf | Ergebnis |
| --- | --- |
| Discovery ungefiltert | 6 eindeutige Testinstanzen |
| `-m unit` | 3 bestanden, Exitcode 0 |
| `-m headless` | 3 bestanden, Exitcode 0 |
| Vereinigungsmenge beider Filter | 4 eindeutige Instanzen; 2 doppelt, 2 fehlen |
| Ungefiltert | 6 ausgeführt, 1 gezielter Fehler, Exitcode 1 |
| `-m "unit and not unit"` | Keine ausgewählten Tests, Exitcode 5 |

Die drei äußeren Vertragstests sind grün, **weil sie den inneren Fehlzustand erwarten und erkennen**. Das ist keine Behauptung, dass alle Tests der Fixture grün wären. Die XML-Auswertung und das Parsen der `--collect-only`-Ausgabe dienen hier nur der kleinen fest abgegrenzten Fixture. Für ein reales Projekt sollte ein strukturierter Reporter oder ein definierter Collection-Hook stabile Identitäten und Outcomes liefern. Keine Summenparsing-Heuristik als allgemeines Freigabe-Gate einsetzen.

## 4. C#/.NET: VSTest und xUnit richtig einordnen

Beim VSTest-Pfad unter `dotnet test` werden xUnit-Traits nach ihrem Schlüssel ausgewählt. Im Originalcode von VSTest v18.0.1 liefert die positive Gleichheitsprüfung ohne passenden Eigenschaftswert keinen Treffer. Eine unklassifizierte Theory kann deshalb in mehreren positiven Suite-Filtern gleichzeitig fehlen. Ungleichheitsfilter haben andere Regeln für fehlende Eigenschaften und sind kein Ersatz für eine explizite Klassifikation.

**Zusätzliche Falle:** Laut Microsoft-Dokumentation kann VSTest bei einer vollkommen leeren Auswahl standardmäßig dennoch Exitcode 0 zurückgeben. Mit folgender RunSettings-Datei wird dieser Fall als Fehler behandelt:

```xml
<RunSettings>
  <RunConfiguration>
    <TreatNoTestsAsError>true</TreatNoTestsAsError>
  </RunConfiguration>
</RunSettings>
```

Das schützt nur vor einem vollständig leeren Lauf. Es sagt nichts darüber aus, ob ein Teilbestand fehlt. Die Aussage gilt für den VSTest-Pfad, nicht pauschal für Microsoft.Testing.Platform oder alle fremden Testadapter.

### Vergleichsfixture für xUnit

Die folgende C#-Variante ist ein **Probeentwurf**, kein ausgeführter C#-Laborlauf. Verwende ein eigenes xUnit-Testprojekt, das VSTest benutzt, mit festgehaltenen Versionen von xUnit, Adapter und Microsoft.NET.Test.Sdk. Ersetze die Datei `TestCoverageFixture.cs`:

```csharp
using Xunit;

public sealed class TestCoverageFixture
{
    [Fact, Trait("Suite", "Unit")]
    public void Unit() => Assert.True(true);

    [Fact, Trait("Suite", "Headless")]
    public void Headless() => Assert.True(true);

    [Theory, Trait("Suite", "Unit"), Trait("Suite", "Headless")]
    [InlineData(1)]
    [InlineData(2)]
    public void Both(int value) => Assert.True(value > 0);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Unclassified(int value) => Assert.Equal(1, value);
}
```

Speichere die oben abgebildete RunSettings-Datei als `strict.runsettings`. Führe für dieses Testprojekt folgende Schritte aus:

```bash
dotnet test --list-tests
dotnet test --list-tests --filter "Suite=Unit"
dotnet test --list-tests --filter "Suite=Headless"
dotnet test --filter "Suite=Unit" --settings strict.runsettings --logger "trx;LogFileName=unit.trx"
dotnet test --filter "Suite=Headless" --settings strict.runsettings --logger "trx;LogFileName=headless.trx"
dotnet test --settings strict.runsettings --logger "trx;LogFileName=all.trx"
```

Erwartung bei einzeln entdeckten Datenzeilen: beide selektiven Läufe melden jeweils drei erfolgreiche Instanzen, die ungefilterte Ausführung deckt den absichtlichen Fehler in `Unclassified(2)` auf. Lies die tatsächlichen Discoveries und TRX-Ergebnisse, bevor du diese Erwartung als bestätigt bezeichnest. Lege eindeutige Identitäten passend zur Adapter-Version fest, statt allein Methoden- oder Anzeigenamen zu vergleichen.

### Reales C#-Beispiel aus einem öffentlichen Avalonia-Projekt

Ein öffentlicher Änderungsvorschlag in MaiksB-Studio zeigt eine konkrete Variante dieser Lücke: Zwei InlineData-Fälle einer gewöhnlichen xUnit-Theory waren ohne Suite-Trait vorhanden; die CI filtert jedoch nach Unit/Integration beziehungsweise Headless. Die betreffende Methode testet synthetisch, dass ein überholter Chat-Stream nach Providerwechsel oder Deaktivierung kein Ergebnis nachträglich veröffentlicht.

[Ursprünglicher Quellstand](https://github.com/MaikHo/MaiksB-Studio/blob/7deb9173367ec997f866ebfcd537ff7c68d04a3a/tests/MaiksB.Studio.Tests/LocalChatPanelHeadlessTests.cs) · [Test-Workflow](https://github.com/MaikHo/MaiksB-Studio/blob/7deb9173367ec997f866ebfcd537ff7c68d04a3a/.github/workflows/desktop-ci.yml) · [geprüfter Korrekturstand](https://github.com/MaikHo/MaiksB-Studio/blob/a4250cd535db2e6c02fd4dcd68733492b7e5aaea/tests/MaiksB.Studio.Tests/LocalChatPanelHeadlessTests.cs).

In diesem exakten Korrekturstand wurde `[AvaloniaTheory, Trait("Suite", "Headless")]` verwendet. Bei der unabhängigen Linux-Gegenprüfung mit Avalonia.Headless.XUnit 11.3.9 und xUnit 2.9.3 waren die beiden Fälle im neuen Filter separat sichtbar und liefen beide erfolgreich. Für Avalonia-Tests ist der korrekte Test-Lifecycle ebenso wichtig wie die Kennzeichnung; der passende Adapter führt die Theory im vorgesehenen Dispatcher-Kontext aus. Das ist ein belegter Testabdeckungseffekt dieses Quellstands, kein Nachweis einer allgemeinen Dispatcher-Fehlerkorrektur oder einer Produkt-/Merge-/Release-Freigabe. Die obige generische C#-Fixture wurde nicht ausgeführt.

## 5. Prüfergebnis im Agenten-Workflow

Bei größeren Änderungen sollte der Agent vor Abschluss mindestens einen überprüfbaren Bericht liefern:

| Feld | Inhalt |
| --- | --- |
| Grundlage | Commit, Testprojekt, Runner, Adapter, Target Framework und Plattform |
| Erwartung | Welche fachlichen Anforderungen und Testinstanzen müssen belegt sein? |
| Discovery und Filter | Entdeckte Identitäten, zugeordnete Jobs, nicht erfasste Fälle |
| Tatsächliche Ausführung | Vollständige Resultatdateien und Outcomes pro Instanz |
| Fehlende oder doppelte Tests | Mengenabgleich mit unabhängig gepflegtem Sollbestand |
| Negativkontrolle | Vor dem Fix muss der konkrete Regressionstest bei demselben fachlichen Fehler rot werden |
| Restpunkte | Skips, nicht geprüfte Plattformen, ausgefallene Jobs, Native vs. Headless |

Bei einem schon einmal fehlgeschlagenen Test muss der Agent die Ursache untersuchen und nicht bloß den Filter verändern, den Test umbenennen, die Assertion abschwächen oder so lange neu starten, bis ein Badge grün ist. Eine beabsichtigte Änderung an der Testauswahl benötigt einen eigenen nachvollziehbaren Grund und eine gezielte Gegenprobe. Auch Testcode braucht Review.

**Praxisregel:** Die grüne CI allein genügt nicht. Die konkrete Regression muss mit den richtigen Datenzeilen, unter dem richtigen Runner und in den zugesagten Prüfbedingungen ausgeführt worden sein.

Weitere Grundlagen: [Agenten-Evals und Tracing in .NET](agenten-evals-tracing-dotnet.md), [ASP.NET-Review und Abnahme](aspnet-review-abnahme.md) sowie [Handbuch Kapitel 9.5 Tests](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md). Das Handbuch trennt Testebenen und fordert unabhängige Regressionstests; diese Vertiefung ergänzt den Identitätsabgleich gefilterter Tests.

## Quellen

- [pytest 9.0.2: Auswahl nach Marker im Originalcode](https://github.com/pytest-dev/pytest/blob/3d10b5148e03eb82b3ee29181dbdc73cf82699e2/src/_pytest/mark/__init__.py#L255-L284)
- [pytest 9.0.2: Rückgabecodes im Hauptablauf](https://github.com/pytest-dev/pytest/blob/3d10b5148e03eb82b3ee29181dbdc73cf82699e2/src/_pytest/main.py#L368-L378)
- [pytest: Marker](https://docs.pytest.org/en/stable/example/markers.html), [Exitcodes](https://docs.pytest.org/en/stable/reference/exit-codes.html)
- [Microsoft Learn: selektive Tests](https://learn.microsoft.com/en-us/dotnet/core/testing/selective-unit-tests?pivots=xunit), [dotnet test mit VSTest](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest)
- [VSTest v18.0.1: Auswertung von Filterbedingungen](https://github.com/microsoft/vstest/blob/ef89ad17b5252e082698557246e61c98bef7a5d5/src/Microsoft.TestPlatform.Common/Filtering/Condition.cs#L91-L130)
- [VSTest v18.0.1: TreatNoTestsAsError](https://github.com/microsoft/vstest/blob/ef89ad17b5252e082698557246e61c98bef7a5d5/src/vstest.console/Processors/RunTestsArgumentProcessor.cs#L154-L164)
- [Avalonia: Headless-XUnit testen](https://docs.avaloniaui.net/docs/testing/headless-xunit), [AvaloniaTheoryAttribute](https://docs.avaloniaui.net/api/avalonia/headless/xunit/avaloniatheoryattribute)

**Prüfgrenze:** Python-Fixture lokal tatsächlich zweimal geprüft; C#-Vergleichsfixture nur entworfen, zusätzlich realer gepinnter Avalonia-Testpfad unabhängig in Linux geprüft. Keine echten LLM-Aufrufe, keine Produktionsdaten, keine native GUI-Abnahme und kein allgemeines Sicherheits- oder Release-Votum.
