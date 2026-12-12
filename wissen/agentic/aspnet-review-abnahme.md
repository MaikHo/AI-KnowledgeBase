---
title: "KI-generierten ASP.NET-Core-PR prüfen: Ein grüner Test reicht nicht"
kind: guide
updated: 2026-12-12
tags: [dotnet, aspnetcore, code-review, tests, autorisierung]
---

# KI-generierten ASP.NET-Core-PR prüfen: Ein grüner Test reicht nicht

**Aufgabe für den Workshop:** Ein Agent schlägt einen lesenden Endpoint für Projektnotizen vor. Der PR zeigt einen grünen Test mit der richtigen Person. Würdest du mergen? Begründe, welche fachlichen Aussagen dieser Test tatsächlich beweist. Prüfe erst selbst, bevor du den Abnahmevorschlag liest.

## Auftrag und Review

Ein angemeldeter Leser darf ausschließlich die Notizen seines Bereichs sehen. Standardmäßig gibt es höchstens zwei Einträge; eine gültige explizite Begrenzung ist 1 oder 2. Fremder Bereich und fehlende Rolle ergeben 403, fehlende Anmeldung 401. Ungültige Eingaben ergeben 400 und keine Notizdaten.

| Prüffrage | Einstufung für die Abnahme | Nachweis, den ich verlange |
| --- | --- | --- |
| Sieht ein angemeldeter Leser nur seinen Bereich? | Merge-Blocker, solange unbelegt | Eigener und fremder Bereich sowie fehlende Leserrolle. Der fremde Bereich liefert weder Ergebnisliste noch Notiztext. |
| Liefert die API zuverlässig einen begrenzten, sortierten Ausschnitt? | Vor Merge prüfen | Standard, erlaubter Teilumfang, Unter- und Obergrenze. Test prüft die exakte Ergebnisfolge und nicht nur HTTP 200. |
| Bleibt ein Eingabefehler vorhersehbar? | Vor Merge prüfen | Fehlende Anmeldung und nicht numerisches Limit getrennt prüfen. Das Labor verlangt hier leere Fehlerantworten; andere APIs können bewusst ein standardisiertes Fehlerobjekt verwenden. |
| Wie verhält sich die Abfrage unter Last? | Nicht durch dieses Labor abgenommen | Datenspeicher und echte Last erst in einer passenden Umgebung prüfen. Dieses Beispiel hat keinen veränderlichen gemeinsamen Zustand; ein Race-Test würde hier eine andere Fragestellung erfinden. |

## Beide Testläufe selbst nachvollziehen

Das [C#-Labor](../../beispiele/aspnet-review-abnahme/Program.cs) verwendet den offiziellen In-Memory-TestServer. Er öffnet keinen Netzwerkport. Drei feste Testidentitäten existieren ausschließlich im Labor. Die Testheader sind **kein Authentifizierungsverfahren für eine bereitgestellte Anwendung**.

```bash
cd beispiele/aspnet-review-abnahme
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet run -c Release --no-build -- guter-fall
dotnet run -c Release --no-build
```

**Ausgeführt am 10.12.2026:** Linux x64, SDK 10.0.404, Microsoft.AspNetCore.TestHost 10.0.15. Locked Restore mit Audit und Release-Build ohne Warnungen. Der schmale Nachweis war **1/1 grün**, der erweiterte **9/9 grün**. Beide laufen bewusst gegen **denselben abgesicherten Endpoint**. Geändert wird die Prüfabdeckung, nicht der geprüfte Code. Es gibt keinen verwundbaren Ausgangsendpoint im Labor.

**Mein Review-Votum:** Mit nur einem positiven Test würde ich die Abnahme zurückstellen. Nach der erweiterten Prüfung ist der enge Laborvertrag abgedeckt. Das ist keine Produktivfreigabe: echte Identität, Datenbankplan, Fehlertelemetrie und Belastbarkeit wurden nicht geprüft. Ein hoher Schweregrad beschreibt hier das Risiko eines fehlenden Nachweises, nicht eine behauptete Sicherheitslücke im veröffentlichten Beispiel.

Weiterlesen: [Integrationstests in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) und [ressourcenbasierte Autorisierung](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resource-based?view=aspnetcore-10.0). Inspiration war [Sandeep Pals Review-Fall](https://www.linkedin.com/posts/sandeeppal_aiengineering-softwaredevelopment-dotnet-share-7536662356450430976-8vKJ/); Anforderungen, Code und Prüfergebnisse sind eine eigene Übung. Zur Einordnung siehe [Vibe Coding oder Agentic Software Engineering?](vibe-coding-agentic-engineering.md).

## Praxisfall: MFA und grünes KI-Review ersetzen keinen Zugriffsnachweis

[DAVISEC, Dezember 2026](https://www.davisec.at/blog/ki-entwickelte-app-pentest.html) berichtet über eine mit KI erstellte Web-App, bei der ein unabhängiger Test trotz MFA und zuvor unauffälliger automatisierter Reviews einen kritischen Fehler in der Zugriffskontrolle aufdeckte. Die im Bericht genannten Modelle fanden den Fehler im ungeleiteten Review zunächst nicht; in einem Lauf mit gezielten Security-Skills wurde er erkannt. Das ist ein Praxisbericht mit einem Fall, keine verlässliche Erkennungsquote und kein Ranking der Modelle. Die Übung oben enthält keinen verwundbaren Ausgangsendpoint; der Fall wurde nicht nachgestellt.

**Prüfregel:** MFA stärkt die Anmeldung. Ob die angemeldete Identität die konkrete Ressource lesen oder ändern darf, muss der Server für die jeweilige Anfrage separat entscheiden. [OWASP](https://cheatsheetseries.owasp.org/cheatsheets/Authorization_Cheat_Sheet.html#validate-the-permissions-on-every-request) empfiehlt standardmäßig zu verweigern und Berechtigungen bei jeder Anfrage zu prüfen. Für die Abnahme sollen die Tests sowohl erlaubte Zugriffe als auch verweigerte Zugriffe ohne gültige Anmeldung, ohne passende Rolle und auf einen fremden Bereich belegen. Bei Verweigerung dürfen keine geschützten Daten zurückgegeben werden. Ein KI-Review hilft, Lücken zu finden; es ersetzt weder diese Tests noch unabhängige Prüfung sicherheitskritischer Änderungen.
