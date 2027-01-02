# ML.NET: Materialisieren von Zeilenreferenzen und reproduzierbare Eingabe

Voraussetzungen: .NET 10 SDK und NuGet-Zugang bzw. vollständiger Paketcache. Die beiden Projekte sind auf Microsoft.ML 5.0.0 und 6.0.0 gesperrt und verwenden dasselbe Programm. Die drei künstlichen Zeilen besitzen nur ID und Score; es wird kein Modell trainiert, kein Server gestartet und kein externer Datensatz benutzt.

```bash
for v in v5 v6; do
  dotnet restore "$v/Probe.csproj" --locked-mode || exit 1
  dotnet build "$v/Probe.csproj" -c Release --no-restore -warnaserror || exit 1
  dotnet run --project "$v/Probe.csproj" -c Release --no-build > "result-$v.txt" || exit 1
  diff -u expected.txt "result-$v.txt" || exit 1
done
```

Die sechs Zeilen dokumentieren echte Beobachtungen. Zuerst wird geprüft, dass die Konstruktion noch keine Eingabezeile liest. In derselben Enumeration mit `reuseRowObject: true` wird ein Objekt fortlaufend befüllt: direkt gelesene Skalarwerte sind verschieden, zurückgehaltene Referenzen dagegen identisch. Auch `ToArray()` kopiert hier nur Referenzen. Eine neue Enumeration verwendet ein eigenes wiederverwendetes Objekt. `reuseRowObject: false` erzeugt pro Eingabezeile ein neues Objekt, und die direkte Projektion auf ein Wertepaar kopiert die beiden Skalare. Der letzte Schritt ist eine absichtliche Negativkontrolle: Eine Quelle wird zwischen zwei vollständigen Enumerationen geändert, entgegen dem Vertrag stabiler wiederholter Eingaben. Das bereits erzeugte Ergebnis bleibt unverändert, aber die zweite Enumeration sieht die Änderung.

Geprüft 02.01.2027, SDK 10.0.404 / Runtime 10.0.15, Linux x64; kein Training, keine Evaluator-Metrik, keine Vektor-/Deep-Copy-, Parallel-, Performance-, Datei- oder Native-Prüfung. Das Beispiel prüft spezifische ML.NET-APIs; eine Python-Nachbildung würde deren Verhalten nicht belegen.

[ML.NET-Klassifikation und Evaluation](../../wissen/dotnet/mlnet-klassifikation.md)
