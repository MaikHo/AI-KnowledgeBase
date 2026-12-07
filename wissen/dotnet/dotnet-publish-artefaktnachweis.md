---
title: "Vom NuGet-Lock zur tatsächlich ausgelieferten Datei"
kind: guide
updated: 2026-12-07
tags: [dotnet, avalonia, sbom, reproducibility, testing]
---

# Vom NuGet-Lock zur tatsächlich ausgelieferten Datei

Ein `packages.lock.json` beantwortet, welche Pakete aufgelöst wurden. Es beantwortet nicht, was ein konkreter Publish für `linux-x64` enthält. Für Release-Entscheidungen zählen beide Ebenen. Ein erfolgreicher CLI-Lauf oder eine grüne Testmatrix ersetzt die Prüfung der tatsächlich verteilten Bytes nicht.

## Fakten: Vier verschiedene Nachweise

| Nachweis | Beantwortet | Beantwortet nicht |
|---|---|---|
| Locked Restore und Paket-SBOM | Welcher Paketgraph für gegebene Ziele aufgelöst und festgeschrieben wurde. | Welche Dateien aus den Paketen in einem konkreten Publish landen. |
| Dateiinventar des Publish | Welche relativen Pfade, Größen und Hashes im Ziel lagen; optional, aus welchem Paketpfad sie stammen. | Ob eingebettete native Komponenten vollständig identifiziert wurden, ob Notices genügen oder ob die Anwendung nativ startet. |
| Artefakt-SBOM und Herkunftsnachweis | Welche Komponenten und Dateien das **tatsächlich verteilte** Artefakt enthält und welche Belege die Zuordnung stützen. | Ob die Lizenzpflichten praktisch erfüllt sind oder eine Freigabe erteilt wurde. |
| Wiederholter Build und nativer Start | Ob definierte Builds gleiche Bytes erzeugen und ob das Ergebnis auf der Zielplattform tatsächlich läuft. | Ob die Bytes auf beliebigen Runnern identisch sind oder andere RIDs funktionieren. |

Drei Hashes getrennt benennen: **NuGet-Content-Hash** für die Lock-Prüfung mit dem SDK-Reader, **Archiv-Hash** über sämtliche `.nupkg`-Bytes, **Datei-Hash** über das ausgelieferte Asset. Bei signierten Paketen können die ersten beiden abweichen; ein bloßer Vergleich von Lockfile und `.nupkg.metadata` berechnet keinen dieser Hashes erneut. Ein Hashvergleich ist außerdem keine Validierung eines Publisher-Zertifikats.

## Praxischeck: Linux-Publish und native SQLite-Identität

Untersucht wurde ein öffentliches Avalonia-.NET-Projekt auf Linux x64 mit SDK 10.0.404, Avalonia 11.3.9 und frameworkabhängigem `linux-x64`-Release-Publish ohne AppHost. Der Solution-Restore war gelockt, **ohne** RID-Override; die RID wurde erst beim Publish gesetzt. Das gewählte Setup teilt keine .NET-Runtime im Publish-Ordner aus. Es ist keine Aussage darüber, welche externen Runtime- oder Systemabhängigkeiten der Zielrechner braucht.

Die [ursprüngliche Pfadkontrolle](https://github.com/MaikHo/MaiksB-Studio/issues/11#issuecomment-7481779248) zeigte:

| Kontrollierte Änderung | Bytevergleich |
|---|---:|
| Normale XAML-Kompilierung, Symbole, unterschiedliche Checkout-Wurzeln, zusätzliches Roslyn-`PathMap` | 49/51 gleich; Desktop-DLL und Desktop-PDB abweichend |
| Unterschiedliche Wurzeln, nur zur Diagnose ohne Avalonia-XAML-Kompilierung | 51/51 gleich |
| Unterschiedliche Wurzeln, nur zur Diagnose ohne Symbole | 48/48 gleich; drei PDBs fehlen |
| Normaler Build, zwei frische Checkouts nacheinander an derselben kanonischen Wurzel | 51/51 gleich |

Im Desktop-PE-Debug-Eintrag bzw. PDB veränderten sich lokale Pfade. Das grenzt die Abweichung auf den XAML-/Symbolpfad ein, nicht auf den NuGet-Lock. Ein kanonischer Checkout-Pfad ist eine reproduzierbare **Versuchsbedingung**; Deaktivieren der XAML-Kompilierung oder Symbole ist hier keine Release-Empfehlung.

Der [separate Dateinachweis](https://github.com/MaikHo/MaiksB-Studio/issues/11#issuecomment-7482862827) ordnete 39 Dateien 28 Paketarchiven zu, während zwölf Dateien aus Projekt-/Hostausgaben stammten. Der [native Kontrolllauf](https://github.com/MaikHo/MaiksB-Studio/issues/11#issuecomment-7484379294) zeigt, warum auch Paketversion und native Komponenten-Version getrennte Felder sind: `SQLitePCLRaw.lib.e_sqlite3` **2.1.13** enthielt für diesen RID eine Bibliothek, deren `sqlite3_libversion()` **3.53.3** meldete. `sqlite3_sourceid()` entsprach dem offiziellen SQLite-Release und der extrahierte Dateihash dem zuvor geprüften Publish-Asset. Das liefert eine konkrete, aber begrenzte Quellzuordnung. Ein sichtbarer ELF-Import wie `libc.so.6` sagt nicht, welche weiteren Komponenten statisch eingebunden wurden.

## Einordnung: Abnahme in sinnvoller Reihenfolge

1. **Eingaben fixieren.** Git-Revision, SDK-Version, RID, Publish-Flags, Lockfiles und relevante Buildumgebung protokollieren. Frisches Ausgabeverzeichnis verwenden.
2. **Dateimenge unabhängig vom Ist ableiten.** Für einen gerade selbst erzeugten, vertrauenswürdigen Build die RID-Auswahl aus zugelassener Build-Metadatenquelle mit dem Lockfile abgleichen. Eigene generierte Dateien eng und explizit zulassen. Fehlendes, Zusätzliches und abweichende Paketbytes müssen bereits beim **Erstellen** des Inventars scheitern, nicht bloß beim späteren Verify. In der [unabhängigen Wiederholung](https://github.com/MaikHo/MaiksB-Studio/pull/86#issuecomment-7484514326) scheiterte die Erstellung in drei getrennten Gegenproben: fehlende native Datei, veränderte native Datei und unbekannte Zusatzdatei. Zwei saubere Builds desselben Checkouts waren in 51/51 Dateien identisch; beim Vergleich mit einem anderen Checkout stimmten alle 39 Paketassets überein, aber sieben Projektausgaben nicht. Da im zweiten Vergleich mehrere Umgebungsfaktoren variieren, ist er kein isolierter Pfadtest. Ein unbekanntes File nie pauschal als Projektausgabe klassifizieren.
3. **Zwei Fragen getrennt testen.** Wiederholte saubere Builds beantworten die Bytefrage für definierte Bedingungen. Ein Start und Funktions-Smoke auf der echten Zielplattform beantworten die Laufzeitfrage. Cross-Publish und Headless sind dafür kein Ersatz.
4. **Das verteilte Paket selbst abnehmen.** Wenn ein Installer oder Archiv entsteht, dessen endgültige Dateimenge und Prüfsumme ebenfalls erfassen. Native Build-/Quellliste, notwendige Notices, SBOM, Lizenzprüfung und erforderliche Freigabe gesondert absichern. Ungeklärte Herkunft nicht als bestanden markieren. Die hier beschriebene Probe hatte weder Installationsartefakt noch native App-Abnahme.

**Vertrauensgrenze:** Ein Manifest aus dem Verzeichnis, das es selbst rechtfertigen soll, attestiert kein fremdes Artefakt. Für übernommene Builds braucht es unabhängig vertrauenswürdige Sollwerte oder verifizierte Provenienz. Auch ein sauberer Datei-Hash beweist nur Byteidentität gegenüber dem gewählten Referenzpunkt.

## Quellen

- [Microsoft: `dotnet publish` und die Inhalte einer Publish-Ausgabe](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-publish)
- [NuGet: Paket-Content-Hash und Archiv-Hash in den Cache-Metadaten](https://github.com/NuGet/Home/wiki/Nupkg-Metadata-File)
- [Avalonia 11.3.9: XAML-Compiler schreibt Assembly und Symbole](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Build.Tasks/XamlCompilerTaskExecutor.cs#L64-L93)
- [SQLite: Versions- und Source-ID-API](https://www.sqlite.org/c3ref/libversion.html) und [Release 3.53.3](https://sqlite.org/releaselog/3_53_3.html)

**Handbuchbezug:** [Kapitel 12.6, Produktivbetrieb](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/06_Produktivbetrieb.md) fordert nachvollziehbare Versionen und kontrollierte Betriebsabnahme. Diese Notiz vertieft die davorliegende Frage, ob das geprüfte Artefakt überhaupt dasselbe ist wie das später ausgelieferte.
