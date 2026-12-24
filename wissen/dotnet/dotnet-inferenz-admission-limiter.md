---
title: ".NET-Inferenz: Nebenläufigkeit begrenzen, ohne Aufträge zu verlieren"
kind: guide
updated: 2026-12-24
tags: [dotnet, scheduling, rate-limiting, local-llm, resource-budgets]
---

# .NET-Inferenz: Nebenläufigkeit begrenzen, ohne Aufträge zu verlieren

**Leitfrage:** Wie kann ein Agent Host lokale Modellanfragen begrenzen, ohne volle Warteschlangen mit verlorenen Aufträgen zu verwechseln?

**Entscheidung:** Ein `ConcurrencyLimiter` kann die Zulassung am Modell-Adapter begrenzen. Er ist **kein Aufgaben- oder Wiederanlaufspeicher**. Für interaktiven Chat mit kleiner lokaler Warteschlange würde ich `OldestFirst` als verständlichen Startpunkt wählen. Für langlebige Arbeit bleibt der Auftrag im Ledger; bekommt ein Worker gerade keinen Slot, wechselt der Run kontrolliert in einen Wartezustand statt zu verschwinden.

## Drei getrennte Grenzen

| Grenze | Technische Aufgabe | Nicht zugesichert |
| --- | --- | --- |
| `PermitLimit` | Anzahl gleichzeitig verliehener Permits im betreffenden Limiter. Ein Aufruf kann mehrere Permits benötigen. | Bytegenaues VRAM-Budget, Provider-Abbruch oder Kapazität über mehrere Prozesse und Direktclients. |
| `QueueLimit` | Anzahl **wartender Permits**, nicht Anzahl wartender Aufträge. Ein wartender Aufruf mit zwei Permits füllt eine Queue mit Limit zwei allein. | Dauerhafte Zustellung. Ein Wartender ist noch nicht gestartet. |
| Run-/Provider-Budget | Start, Deadline, Retry und fachlichen Status getrennt im Host führen; Prozess bzw. Provider muss die freigegebene Arbeit wirklich beendet haben. | Dass der Modellserver beim Client-Timeout tatsächlich sofort aufhört; keine Leistungs- oder Hardwaregarantie. |

## Quellcode-Befund: `NewestFirst` kann bereits Wartende verdrängen

Der [.NET-Quellcode](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/ConcurrencyLimiter.cs#L115-L194) unterscheidet bei voller Queue: `OldestFirst` lehnt den ankommenden Aufruf ab. `NewestFirst` kann ältere Wartende aus der Queue nehmen, damit der neue Aufruf Platz findet, sofern sein Bedarf in das Queue-Limit passt. Beide Fälle liefern eine Lease mit `IsAcquired == false` für die jeweils abgewiesene Anfrage. `OldestFirst` ist damit noch keine Garantie für Fairness zwischen Nutzern, und `NewestFirst` ist **keine** verlässliche Prioritätsqueue für angenommene Aufgaben.

Der [reproduzierbare .NET-Test](../../beispiele/dotnet-inferenz-admission/Program.cs) belegt im laufenden Prozess:

| Fall | Kontrollierter Aufbau | Ergebnis |
| --- | --- | --- |
| FIFO unter Druck | 1 aktives Permit, 1 Queue-Permit; erster Aufruf wartet, zweiter trifft ein. | Zweiter wird abgewiesen; erster erhält den Slot nach Freigabe. |
| Neueste Anfrage bevorzugt | Identischer Aufbau mit `NewestFirst`. | Bereits wartender erster Aufruf wird abgewiesen; zweiter erhält den Slot. |
| Gewicht und Abbruch | 2 aktive, 2 wartende Permits; genau ein Wartender benötigt beide Queue-Permits. | Weiterer Aufruf wird zuerst abgewiesen. Abbruch gibt Kapazität zum Warten zurück; ein Ersatz läuft erst nach Freigabe des aktiven Lease an. |

**Ausgeführt:** Linux x64, SDK 10.0.404, NuGet-Paket `System.Threading.RateLimiting` 10.0.0 und nachgeschlagener Quellcode desselben Tags. 3/3 deterministische Fälle, ohne Sleeps und ohne Modell-/GPU-Aufrufe; ein großzügiges Zeitlimit verhindert den hängenden Prüfprozess. Die Bibliothek im [dotnet/runtime-Quellbaum](https://github.com/dotnet/runtime/blob/v10.0.0/LICENSE.TXT) ist MIT-lizenziert. Die Aussage gilt für die getestete Implementierung und nicht für verschiedene Provider-Queues.

### FIFO kann ein freies Permit absichtlich ungenutzt lassen

**Quellenprüfung am 19.12.2026, .NET 10.0.0:** Stell dir zwei Permits vor. Eines ist belegt; ein Hintergrundauftrag wartet auf beide. Kommt nun ein Chat mit Bedarf eins hinzu, lässt ihn `OldestFirst` nicht am bereits Wartenden vorbei. Das freie Permit bleibt vorerst ungenutzt. `AcquireAsync(1)` wartet in diesem Beispiel; `AttemptAcquire(1)` wird abgewiesen. Die [Microsoft-Tests für beide Aufrufe](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.RateLimiting/tests/ConcurrencyLimiterTests.cs#L488-L561) decken das ab. Beim [Freigeben](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/ConcurrencyLimiter.cs#L246-L309) prüft der Limiter den nächsten Wartenden und sucht nicht nach einem kleineren Bedarf weiter hinten. Die Upstream-Tests wurden gelesen, hier aber nicht ausgeführt.

`NewestFirst` kann dem kleineren Neuankömmling das freie Permit geben. Das erhöht in diesem Fall die Auslastung, bevorzugt aber nicht gezielt den Chat: Auch ein neuer Hintergrundjob könnte vorbeiziehen. Wenn einzelne PDF-Seiten und Chats denselben Endpunkt teilen, entscheide deshalb im Host, **welcher Auftrag als Nächstes zugelassen wird**, statt Chat-Vorrang aus dem Limiter-Modus abzuleiten. Bei gewichteten Aufträgen neben der Wartezeit auch freie Permits bei nichtleerer Queue beobachten. Die Quellenprüfung sagt nichts über gemessene GPU-Auslastung oder Wartezeiten aus.

### Verfügbarkeitsprobe mit null Permits

**Quellenprüfung 14.12.2026, .NET 10.0.0:** `AttemptAcquire(0)` prüft, ob gerade ein Permit verfügbar ist, reserviert aber keines. `AcquireAsync(0)` kann bei voller Auslastung auf Verfügbarkeit warten; der wartende Eintrag erhöht dann `CurrentQueuedCount` nicht, weil der Zähler Permits und keine Anfragen erfasst. Eine erfolgreiche Null-Permit-Probe zählt zu `TotalSuccessfulLeases`, ohne freie Kapazität zu verbrauchen. Das zeigen die [Implementierung](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/ConcurrencyLimiter.cs#L76-L215) und die Upstream-Tests für [Warten auf Verfügbarkeit](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.RateLimiting/tests/ConcurrencyLimiterTests.cs#L403-L433) und [Statistik](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.RateLimiting/tests/ConcurrencyLimiterTests.cs#L969-L997).

**Die Probe kann grün sein, obwohl der Chat keinen Slot bekommt:** Im FIFO-Beispiel oben meldet `AttemptAcquire(0)` das eine freie Permit als verfügbar. `AttemptAcquire(1)` lehnt den Chat dennoch ab, weil der ältere Auftrag auf zwei Permits wartet. Der [Quellcode zu `AttemptAcquire`](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/ConcurrencyLimiter.cs#L75-L113) prüft beim Null-Permit-Aufruf nur die freie Kapazität; der [positive Aufruf berücksichtigt die Warteschlange](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/ConcurrencyLimiter.cs#L195-L222). Ein Dashboard sollte eine solche Probe daher als „freie Kapazität“ und nicht als „Chat kann sofort starten“ anzeigen. Das ist eine Ableitung aus dem Quellcode, kein zusätzlicher Laufzeittest.

Für die Inferenz deshalb den Slot mit einem positiven Permit-Bedarf anfragen und erst nach erfolgreicher Lease starten. Im Dashboard tatsächliche Modellstarts aus dem Adapter zählen, nicht aus allen erfolgreichen Leases ableiten. Die Upstream-Tests für Null-Permit-Aufrufe wurden gelesen, hier aber nicht ausgeführt.

### Verkettete Limiter geben nicht jedes verbrauchte Budget zurück

[.NET 10.0.0: `CreateChained`](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/ChainedRateLimiter.cs#L80-L194) fragt die Limiter in der angegebenen Reihenfolge ab. Scheitert ein späterer Schritt, ruft die Kette `Dispose()` auf den bereits erhaltenen Leases auf, in umgekehrter Reihenfolge. Das gibt ein [Nebenläufigkeits-Permit](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/ConcurrencyLimiter.cs#L397-L407) zurück; ein bereits entnommener [Token-Bucket-Token](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/TokenBucketRateLimiter.cs#L433-L460) wird dadurch nicht erstattet. Die Kette ist keine atomare Budgetbuchung.

**Praxisprobe am 20.12.2026:** Auf Linux mit .NET SDK 10.0.405 und ASP.NET Core Runtime 10.0.16 wurden drei deterministische C#-Fälle ohne automatische Auffüllung, Provider oder Modell geprüft. Das Budget war ein Token und das Nebenläufigkeitslimit ein Platz.

| Reihenfolge und Situation | Ergebnis |
| --- | --- |
| Token-Bucket zuerst, Platz bereits belegt | Aufruf abgewiesen, Token trotzdem verbraucht. Nach Freigabe des Platzes bleibt der nächste Versuch bis zur Auffüllung abgewiesen. |
| Platz zuerst, Platz bereits belegt | Aufruf abgewiesen, Token nicht angerührt. Nach Freigabe startet der nächste Versuch. |
| Platz zuerst, `AcquireAsync` wartet beim leeren Token-Bucket in dessen Queue | Der Platz bleibt während des Wartens belegt. Der Abbruch gibt ihn zurück. |

Zähle also getrennt: vor der Ausführung abgewiesen, Gebühreneinheit beziehungsweise Token im eigenen Budget verbucht und tatsächlicher Worker-Start. Soll nur ein gestarteter Hintergrundauftrag Budget verbrauchen, darf der erste Fall nicht stillschweigend als „kostet nichts“ gelten. Die umgekehrte Reihenfolge ist ebenfalls keine allgemeine Lösung: Ein wartender zweiter Limiter kann einen Platz für Chats blockieren. Dafür im Host festlegen, ob die zweite Prüfung sofort ablehnt oder warten darf. Der Test misst weder tatsächliche Modell-Tokens noch GPU-Last.

## Praxisprobe: Modellname ist nicht die Ressource

Ein lokaler Modellserver kann mehrere Modellnamen oder Providerprofile anbieten, die in Wirklichkeit dieselbe GPU nutzen. Ein Limit von **einer** laufenden Anfrage pro Modellname ist deshalb noch kein Limit von einer Anfrage pro gemeinsamem Backend.

**Quellenstand .NET 10.0.0:** Bei `PartitionedRateLimiter.Create` bestimmt der vom Host gewählte Schlüssel, welcher Limiter wiederverwendet wird. Die [Implementierung](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/DefaultPartitionedRateLimiter.cs#L74-L105) leitet Zulassung und Statistik an genau diesen Limiter weiter. [RateLimitPartition.GetConcurrencyLimiter](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/RateLimitPartition.cs#L28-L40) erstellt dafür die Nebenläufigkeitsgrenze. Zwei Schlüssel können also unabhängig jeweils ein Permit verleihen, auch wenn beide Anfragen dieselbe Hardware beanspruchen. Der Schlüssel ist eine Entscheidung des Hosts, kein Nachweis einer physischen GPU- oder Prozessgrenze.

**Ausgeführt am 24.12.2026:** [C#-Probe](../../beispiele/dotnet-inferenz-admission/Program.cs) mit SDK 10.0.404 und Paket 10.0.0 sowie [Python-Vergleich](../../beispiele/dotnet-inferenz-admission/partitioned_capacity_probe.py) mit `threading.BoundedSemaphore`. Beide prüfen dieselben synthetischen Ressourcengruppen ohne Timer, Modellaufrufe und echte Benutzer. Die Python-Variante ist absichtlich eine sequenzielle Gegenprobe, keine lock-freie nebenläufige Partitionierungsimplementierung.

| Aufbau | Beobachtetes Ergebnis |
| --- | --- |
| Ein Permit je Modellname A und B | A und B werden gleichzeitig zugelassen; ein zweiter A-Aufruf nicht. |
| Ein gemeinsamer Backend-Schlüssel für A und B | A belegt das einzige Permit; B wird abgelehnt und erst nach ausdrücklicher Freigabe zugelassen. |
| Zwei Backend-Permits, höchstens eines je Nutzer | Nach A wird ein zweiter A abgewiesen; das für die zweite Prüfung kurz genommene Backend-Permit wird zurückgegeben. B erhält es; C wird am Backend-Limit abgewiesen. |
| Zwei getrennte Limiter-Instanzen mit identischem Backend-Schlüssel | Beide gewähren je ein Permit. Gleichlautende Schlüssel teilen keinen Zustand zwischen Instanzen. |

Die vier neuen C#-Fälle und drei bisherigen Fälle bestanden zweimal (7/7); die vier Python-Fälle bestanden zweimal (4/4). Die C#-Kette benutzt `CreateChained` mit zwei Concurrency-Limitern und sofortiger `AttemptAcquire`-Prüfung; die [Kettenimplementierung](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/ChainedPartitionedRateLimiter.cs#L59-L119) fragt die Limiter in Reihenfolge ab und räumt bei Ablehnung vorherige Leases auf. Das darf nicht auf den oben beschriebenen Token-Bucket oder wartende Ketten verallgemeinert werden.

**Host-Regel:** Erst modell- und datenschutzkonform routen, danach die tatsächlich gemeinsam verwaltete Backend-Kapazität begrenzen. Verwendet der Host mehrere Modellprofile für dieselbe Ressource, sollten diese Zugriffspfade denselben zentralen Budget-Owner verwenden. Zusätzlich sind pro Nutzer bzw. Klasse eigene Zulassungsgrenzen möglich. Mehrere Host-Instanzen benötigen einen tatsächlich gemeinsamen Kapazitätsvertrag; ein identischer String in zwei Prozessen reicht nicht. Keine automatische Ableitung aus einer IP-Adresse, Modellbezeichnung oder theoretischen VRAM-Größe. Die Probe belegt nur In-Process-Admission, keine Aussage über Ollama/LM Studio, Modellgüte, GPU-Auslastung oder tatsächlich sinnvolle Parallelität und keine Messung der Laufzeitgrenze über Prozesse hinweg.

## Einbauentscheidung für einen Agent Host

1. **Nach dem Routing, vor der Inferenz:** Nur einen Host-Pfad für dieses Modellbudget zulassen oder Kapazität pro tatsächlich getrenntem Backend verwalten. Ein Modell darf die Permit-Gewichtung nicht selbst festlegen. Bei ungemessener GPU-Last mit einem Slot anfangen, nicht VRAM in theoretische Permits umrechnen.
2. **Interaktiv abweisen, Hintergrund zurückstellen:** Chat gibt bei voller Queue einen sichtbaren Status zurück. Hintergrund-Run hält im Ledger eine geplante Wiederaufnahme (mit Budget und Grund) fest; keine ungebremste Retry-Schleife. Persistenter Claim und Prozess-Lease lösen verschiedene Probleme. Das ist eine Ergänzung zum [Wiederanlauf- und Channel-Vergleich](../agentic/workflow-checkpoints.md).
3. **Lease-Scope entspricht belegter Ausführung:** Beim Streaming Lease nicht nach Rückkehr der HTTP-Header freigeben, sondern erst nach abgeschlossenem Stream bzw. nach kontrolliertem Abbruch. Wenn das Backend Abbruch nicht bestätigt, ist „Client wartet nicht mehr“ eine andere Metrik als „GPU-Slot frei“. Regel und Fehlerpfad explizit messen, statt automatisch einen anderen Provider aufzurufen.
4. **Drei Betriebsmetriken:** Wartezeit, Zulassungsablehnungen und tatsächliche Laufdauer getrennt erfassen. Bei interaktiv und Hintergrund als verschiedenen Klassen auch getrennte Werte. Für eine mehrprozessige Laufzeit braucht es einen gemeinsamen Owner oder einen explizit verteilten Kapazitätsvertrag.

## Ollamas Überlastsignale nicht mit dem Aufgabenstatus verwechseln

**Quellstand 11.12.2026, Ollama v0.40.21.** Die [Ollama-FAQ](https://docs.ollama.com/faq#how-do-i-manage-the-maximum-number-of-requests-the-ollama-server-can-queue) nennt `OLLAMA_MAX_QUEUE`. Im geprüften [Scheduler](https://github.com/ollama/ollama/blob/v0.40.21/server/sched.go#L247-L260) meldet der Pfad für eine volle `pendingReqCh` `ErrMaxQueue`. Ist ein geeigneter Runner bereits geladen und muss nicht neu geladen werden, nimmt der Scheduler einen anderen Pfad. Das Limit ist daher kein globales Limit für alle aktiven und wartenden Modellaufrufe. Der [native HTTP-Fehlerpfad](https://github.com/ollama/ollama/blob/v0.40.21/server/routes.go#L3696-L3715) übersetzt `ErrMaxQueue` in HTTP 503; diese Funktion setzt dabei keinen `Retry-After`-Header. Der [HTTP-Standard](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.6.4) erlaubt den Header, schreibt ihn aber nicht vor. Ein 503 ohne gesicherte Herkunft kann auch von einem Proxy oder einer anderen Überlastursache stammen.

**Host-Regel:** Lokale Aufträge vor dem Modellaufruf nach Budget zulassen. Einen vom Provider abgewiesenen Modellaufruf und einen noch wartenden Fachauftrag getrennt zählen. Für Hintergrundarbeit einen begrenzten nächsten Versuch im Aufgabenstatus speichern, nicht auf einen größeren Kontext oder eine längere Provider-Queue ausweichen. Wenn bei einer Tool-Wirkung unklar ist, ob der externe Effekt schon eingetreten ist, vor dem Wiederholen nachsehen. Hier schließt [Handbuch 7.6 zu Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) an.

**Prüfvorschlag, nicht ausgeführt:** Derselbe Fake-Provider-Test in C# und Python liefert nacheinander (1) Host-Queue voll, kein HTTP-Aufruf, (2) Provider-503, ein budgetierter Aufschub, (3) HTTP 200 mit [spätem Streamfehler](../lokal/ollama-streaming-abschluss-und-abbruch.md), keine Erfolgsmeldung. Prüfe getrennte Zähler und zusätzlich, dass eine bereits begonnene Schreibwirkung nicht erneut ausgelöst wird. Die bisherigen drei Tests oben bleiben reine Limiter-Tests; hier wurde kein Ollama-Server belastet.

## Praxisfall: PDF-Seiten und Chat konkurrieren am selben Modell

**Quellenprüfung am 19.12.2026, kein Lasttest:** Im [vLLM/Aspire-Beispiel](vllm-aspire-lokale-inferenz-und-pdf.md) holen sich der [Chat](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.Web/Components/Pages/Chat/Chat.razor#L3) und die [Bildextraktion](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.Web/Program.cs#L13-L38) ihren `IChatClient` aus derselben Registrierung. Der [PDF-Wrapper](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.Web/Services/Ingestion/PdfPageRenderingClient.cs#L23-L41) wartet pro Dokument auf eine vollständig transkribierte Seite, bevor er die nächste verarbeitet. Das serialisiert die Seiten **eines** PDFs, priorisiert aber weder Chats noch begrenzt es die Zahl gleichzeitig begonnener Dokumente. Der [Embedding-Dienst im AppHost](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.AppHost/AppHost.cs#L70-L78) ist ein eigener Endpunkt, übernimmt diese Bilder aber nicht. Die geprüften Stellen belegen keine Priorisierung im Server und sagen nicht, wie lange ein Chat warten muss.

**Empfehlung für einen eigenen Host:** Einen PDF-Auftrag separat und dauerhaft vormerken, aber die Kapazität pro Modellaufruf zuteilen. Bei einer eigenen seitenweisen Verarbeitung nach jeder abgeschlossen bestätigten Seite die Lease freigeben. Dadurch kann eine bereits wartende Chat-Anfrage vor der nächsten PDF-Seite zugelassen werden, wenn der Host dieser Warteschlange tatsächlich Vorrang gibt. Ein Permit nur um den ganzen PDF-Wrapper hält den Slot bis zum Dokumentende. Bereits gestartete Inferenz wird durch diese Regel nicht unterbrochen; „Client hat abgebrochen“ allein ist kein freier Slot.

### Praxisprobe: Permit für das Dokument oder für die Seite

**Ausgeführt am 24.12.2026:** Die [C#-Probe](../../beispiele/dotnet-inferenz-admission/Program.cs) mit .NET SDK 10.0.404 und System.Threading.RateLimiting 10.0.0 sowie der [Python-Vergleich](../../beispiele/dotnet-inferenz-admission/pdf_chat_lease_probe.py) mit einer echten BoundedSemaphore verwenden vier deterministische Ablaufspuren. PDF-Seite, Chat und Terminalmeldung sind synthetische Ereignisse; das Beispiel rendert kein echtes PDF und ruft kein Modell auf. Es werden keine Zeitstempel oder Durchsatzwerte gemessen.

| Synthetischer Ablauf | Nachweis |
| --- | --- |
| Ein Permit für das gesamte Dokument | Während Seite 1 und nach ihrem Abschluss bleibt Chat abgewiesen; erst nach Dokumentabschluss wird er zugelassen. |
| Ein Permit je Seite | Laufende Seite wird nicht unterbrochen; nach bestätigtem Abschluss lässt der Host ausdrücklich den wartenden Chat vor Seite 2 zu. Während Chat läuft, erhält Seite 2 kein Permit. Nach Chatabschluss kann sie fortfahren. |
| Begrenzter Chat-Vorrang als Host-Regel | Bei zwei wartenden Chats und einer PDF-Seite ergibt das beispielhafte Burst-Limit 1 die Reihenfolge Chat A → Seite 2 → Chat B. Die Regel ist explizit, kein Verhalten des Limiters selbst. |
| Client-Cancellation ohne Terminalmeldung | Ein abgebrochenes Warten belegt keine Beendigung der laufenden Seite. Das Permit bleibt belegt; erst die simulierte terminale Bestätigung gibt es zurück. |

Alle vier neuen und sieben vorherigen C#-Fälle bestanden zweimal (11/11); Python vier Fälle zweimal (4/4). Die Probe verwendet sofortige Zulassung (QueueLimit = 0 bzw. nicht blockierende Semaphore). Die wartenden Aufgaben werden in einer kleinen sequenziellen Host-Spur modelliert; kein Scheduler für mehrere Prozesse und keine allgemeine Fairnessgarantie. Der begrenzte Chat-Vorrang demonstriert nur eine konkrete Gegenprobe gegen unbegrenzte Priorität und keine optimale Produktionseinstellung. Die echte Modell-/PDF-Lastprüfung bleibt offen: Erst mit einem kontrollierten Server und identischen Dokumenten können Wartezeit, erster sichtbarer Chat-Text, bestätigter Seitenabschluss, Abbruch und Gesamtdurchsatz gemessen werden. Eine höhere erlaubte Parallelität folgt aus dieser Probe nicht.

## Start und Quellen

```bash
dotnet restore beispiele/dotnet-inferenz-admission --locked-mode
dotnet run --project beispiele/dotnet-inferenz-admission --no-restore -c Release
python3 beispiele/dotnet-inferenz-admission/partitioned_capacity_probe.py
python3 beispiele/dotnet-inferenz-admission/pdf_chat_lease_probe.py
```

- [Microsoft Learn: ConcurrencyLimiterOptions (.NET 10)](https://learn.microsoft.com/en-us/dotnet/api/system.threading.ratelimiting.concurrencylimiteroptions?view=aspnetcore-10.0): Kapazitätsparameter und Queue.
- [Microsoft: ConcurrencyLimiter am Tag v10.0.0](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/ConcurrencyLimiter.cs): Überlauf, Lease-Freigabe und Cancellation-Verbuchung.
- [Technisches Handbuch 11.2 Modell-Routing](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/02_Modell-Routing.md): Erst zulässiges Modell auswählen; dieser Artikel setzt danach an, wenn beim Zielmodell kein freier Slot vorhanden ist.
