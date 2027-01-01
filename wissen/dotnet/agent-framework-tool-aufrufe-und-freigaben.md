---
title: "Microsoft Agent Framework: Wer führt einen Tool-Aufruf aus?"
kind: guide
updated: 2027-01-01
tags: [dotnet, agentic, tool-calling, skills, governance]
description: "Wie sich Tool-Schleife, parallele Ausführung und fachliche Freigabe am .NET-Agenten voneinander trennen lassen."
---

# Microsoft Agent Framework: Wer führt einen Tool-Aufruf aus?

Das Modell kann ein Werkzeug vorschlagen. Eine Middleware kann es aufrufen. Die Anwendung muss aber entscheiden, ob **dieser Benutzer in diesem Projekt genau diese Aktion** ausführen darf. Diese drei Aufgaben gehören nicht in dieselbe Entscheidung.

## Eine Tool-Schleife, ein Verantwortlicher

| Aufbau | Wer führt automatisch aus? | Was die Anwendung festlegt |
| --- | --- | --- |
| Direktes `IChatClient` | Nur eine ausdrücklich konfigurierte automatische Ausführung, etwa `UseFunctionInvocation`. Ohne sie bekommt der Aufrufer je nach Client/Provider den Tool-Vorschlag zur eigenen Verarbeitung. | Entweder die Middleware ausführen lassen oder den Aufruf selbst kontrolliert abarbeiten. Nicht beides für denselben Vorschlag. |
| `ChatClientAgent` mit Standardverdrahtung | Der Agent versieht den Client mit seinen Standard-Decorators, darunter Mechanismen für Tool-Aufrufe. | Fachliche Funktionen und Richtlinien registrieren; nicht zusätzlich eine zweite Ausführungsschleife davor bauen. |
| `ChatClientAgent` mit `UseProvidedChatClientAsIs = true` | Der Agent übernimmt den gelieferten Client unverändert. | Die benötigten Decorators bewusst konfigurieren. Optionen für vom Agenten eingebaute Decorators wirken hier nicht automatisch. |

Geprüft im [Quellcode des Konstruktors](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgent.cs#L151-L163), in den [Agent-Optionen](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentOptions.cs#L49-L75) und in der [offiziellen IChatClient-Dokumentation](https://learn.microsoft.com/en-us/dotnet/ai/ichatclient). Referenz: Agent Framework für .NET 1.29.0, Commit `05e5fe82a560672d6a04d688e294f5d1732daefc`, Quellprüfung am 09.12.2026.

**Mehrere Vorschläge sind noch keine parallele Ausführung.** `ChatOptions.AllowMultipleToolCalls` betrifft die Antwort des Modells. `AllowConcurrentInvocation` regelt die Ausführung der vorgeschlagenen Funktionen; beim Standardaufbau ist sie nach den Agent-Optionen standardmäßig nicht parallel. Beim eigenen Client-Stack gilt stattdessen die Einstellung der tatsächlich eingesetzten Middleware.

## Skills einsetzen, ohne ihnen pauschal Rechte zu geben

Der [Skills-Provider](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/Skills/AgentSkillsProvider.cs#L318-L345) unterscheidet beim geprüften Stand zwischen Skill laden, Ressource lesen und Skript ausführen. Die Werkzeuge werden standardmäßig mit einer Freigabeanforderung versehen, sofern die jeweilige Option nicht deaktiviert wird. Die [optionalen automatischen Freigaberegeln](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/Skills/AgentSkillsProvider.cs#L83-L142) prüfen den Werkzeugnamen. Das genügt nicht als fachliche Autorisierung.

**Empfehlung:** Reservierte Namen eindeutig halten und nur die tatsächlich im Katalog freigegebene Werkzeugregistrierung verwenden. Prüfe bei der Ausführung zusätzlich Benutzer, Projekt, Ressource und Aktion. Ein Leseschritt kann dadurch automatisch laufen, ohne dass derselbe Agent beliebige Skripte oder Schreibvorgänge ausführen darf. Die Person entscheidet über die Wirkung, etwa „diesen Entwurf veröffentlichen“, nicht darüber, welcher Decorator angeschaltet wird.

## Abnahme vor dem Einsatz

1. Einen synthetischen Modellaufruf mehrere Tools vorschlagen lassen. Ein Aufrufzähler am tatsächlichen Adapter muss für jeden zugelassenen Vorschlag genau eine Ausführung zeigen.
2. Nach einer Freigabe den Projektzugriff entziehen und den Run wieder aufnehmen. Erwartung: Die Anwendung prüft die aktuellen Rechte und schreibt nichts. Der [eingebaute Abgleich ausstehender Vorschläge mit der aktuellen Tool-Auswahl](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentOptions.cs#L194-L229) ersetzt diese Fachprüfung nicht.
3. Zwei zulässige Aktionen mit demselben Ziel ausprobieren. Wenn ihre Reihenfolge zählt, darf eine parallele Ausführung den fachlichen Vertrag nicht verletzen. Im Zweifel zunächst sequenziell ausführen.

Das ist ein **Abnahmeplan**. Die unten ergänzte .NET-Praxisprobe belegt Teile der ersten beiden Fälle in einer synthetischen, nicht streamenden Umgebung; eine reale Provider-/Modellprüfung und der parallele dritte Fall bleiben offen. Die Quellprüfung belegt die Schnittstellen und beschriebenen Defaults, nicht die Qualität des Tool Callings eines bestimmten lokalen Modells. Für kleine Modelle lohnt zusätzlich ein [reproduzierbares Tool-Eval](../agentic/openai-cookbook-tool-eval-python-und-csharp.md).

## Middleware und Streaming gemeinsam prüfen

[Microsoft Learn, Agent Middleware](https://learn.microsoft.com/en-us/agent-framework/concepts/agents/middleware/) unterscheidet beim .NET Agent Framework drei Ebenen: Agentenlauf, Funktionsaufruf und `IChatClient`. Für den Agentenlauf gibt es getrennte Callbacks für normale und gestreamte Antworten. Registrierst du nur die nicht streamende Variante, dokumentiert Microsoft einen Wechsel zur nicht streamenden Ausführung, damit diese Middleware ihre Arbeit erledigen kann. Dass der Aufrufer eine Streaming-Methode verwendet, beweist dann nicht, dass die Antwort stückweise sichtbar wird.

Am [gepinnten Quellstand `05e5fe82`](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/AnonymousDelegatingAIAgent.cs#L174-L189) wartet der Rückfallpfad zuerst auf die fertige `AgentResponse`. Erst danach formt `ToAgentResponseUpdates()` sie in Updates um. Aus mehreren Updates allein lässt sich deshalb **kein frühes erstes Update** folgern. Der [umgekehrte Weg](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/AnonymousDelegatingAIAgent.cs#L122-L131) führt einen nur streamenden Callback auch für einen nicht streamenden Lauf aus und sammelt dessen Updates zu einer Antwort. Der Befund gilt für diesen Wrapper und diesen Quellstand, nicht automatisch für andere Middlewareebenen.

**Praktische Prüfung:** Prüfe den ersten sichtbaren Teil der Antwort und den Abschluss getrennt. Vergleiche einen Lauf ohne Middleware mit dem vorgesehenen Middleware-Aufbau. Wenn du sowohl Eingaben als auch gestreamte Ausgaben prüfen musst, verwende ausdrücklich die dafür vorgesehenen Callbacks und teste beide Wege. Das ist eine Auswertung der offiziellen Dokumentation am 10.12.2026, kein eigener Lauf und keine Aussage über jeden historischen Paketstand.

### Praxisprobe: Streaming-Middleware und erstes sichtbares Update

Am 01.01.2027 mit dem tatsächlichen .NET-SDK Microsoft.Agents.AI 1.29.0 und Microsoft.Extensions.AI 11.0.1 überprüft. Der [AIAgentBuilder](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/AIAgentBuilder.cs) unterstützt getrennte und einen gemeinsamen Callback. Die [Implementierung des Wrappers](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/AnonymousDelegatingAIAgent.cs) erklärt den Wechsel der tatsächlichen Aufrufmethode. Die aktuelle offizielle Microsoft-Dokumentation bestätigt diese Auswahl.

Der [reproduzierbare C#-Prüfling](../../beispiele/agent-framework-stream-middleware/README.md) lässt einen synthetischen Client am Ende einer Antwort an einer expliziten Barriere warten. Die Streaming-Methode gibt vor dieser Barriere bereits den Text `first` aus. Die Batch-Methode kann erst nach Freigabe `first-final` zurückgeben. Die Probe prüft den tatsächlichen Client-Aufruf, den Middleware-Callback und den ersten **Text**, nicht nur ein mögliches Metadaten-Update.

| Aufruf des Agenten | Registrierte Agent-Run-Middleware | Tatsächlicher Clientpfad | Text vor Freigabe sichtbar |
| --- | --- | --- | --- |
| RunStreamingAsync | keine | Streaming | ja |
| RunStreamingAsync | nur runFunc | Batch | nein |
| RunStreamingAsync | beide Callbacks | Streaming | ja |
| RunStreamingAsync | sharedFunc | Streaming | ja |
| RunAsync | nur runStreamingFunc | Streaming, dann gesammelt | nein |

Alle fünf Profile lieferten am Ende denselben Text `first-final`. Die unterschiedliche Sichtbarkeit wird nicht über eine vermutete Mindestlatenz, sondern an der kontrollierten Barriere geprüft. Der gemeinsame Callback ruft den nächsten Agenten einmal auf; der Wrapper kann dabei weiterhin Updates liefern, ohne dass dieser Callback deren Inhalt verarbeitet. Wenn du dagegen Ausgaben in der Middleware prüfen oder verändern musst, sind separate passende Batch- und Streaming-Callbacks sinnvoll.

**Grenze:** Der Test läuft auf Linux x64 mit SDK 10.0.404 und Runtime 10.0.15, ohne Modell, Netzwerk, Tools, Abbruch, persistente Historie oder Produktionslast. Die fünf Profile sind eigene SDK-Laufzeitbelege; aus ihnen folgt keine tatsächliche Millisekunden-, Throughput- oder Tokenmessung und kein allgemeiner Vertrag für andere Middlewareebenen oder Python. Diese Unterscheidung ist konsistent mit [Handbuch Kap. 4.1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/04_Agenten_und_Subagenten/01_Agentenarchitektur.md), das beobachtbare Fähigkeiten als Entscheidungsgrundlage verlangt.

## Python 1.27.0: Ein Freigabedialog ersetzt keine aktuelle Policy-Prüfung

**Quellenstand 12.12.2026; nicht ausgeführt.** Die [Python-Release-Notes für 1.27.0](https://github.com/microsoft/agent-framework/releases/tag/python-1.27.0) und der [versionierte Function-Calling-Vertrag](https://github.com/microsoft/agent-framework/blob/5aac71c017b46647006afc475825accb54694523/docs/specs/004-python-function-calling-loop.md#approval-request-and-resume) unterscheiden zwei Entscheidungen. In einer gespeicherten gemischten Aufrufgruppe kann bereits feststehen, dass ein einzelner lokaler Aufruf nach damaliger Einstufung keine Rückfrage braucht. Eine spätere Änderung von `approval_mode` widerruft diese Einstufung nicht rückwirkend. Der gespeicherte Status setzt vorhandene Funktions- und Sicherheitsmiddleware laut Vertrag nicht außer Kraft. Das Framework liefert damit aber nicht automatisch eine Fachprüfung: [Der Quellcode](https://github.com/microsoft/agent-framework/blob/5aac71c017b46647006afc475825accb54694523/python/packages/core/agent_framework/_tools.py#L2528-L2548) ruft das Werkzeug direkt auf, wenn keine Middleware konfiguriert ist. Wartet der Aufruf dagegen nur auf Host-Eingaben und nicht auf eine Freigabegruppe, beschreibt der Vertrag eine neue Einstufung nach der aktuellen Tool-Policy. Die Quelle weist für den kombinierten Fall einschließlich Sitzungsserialisierung eine noch nicht zugeordnete dedizierte Regression aus. Daraus folgt weder dieselbe Semantik in .NET noch ein eigener Laufzeitnachweis.

**Für den Host:** Bei einer Wiederaufnahme Berechtigung und Ressource vor einer Wirkung erneut aus dem führenden System prüfen. Eine UI-Antwort oder gespeicherte Einstufung ersetzt diese Prüfung nicht. Das entspricht auch dem [Handbuch Kap. 7.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/05_Human_in_the_Loop.md). Für C# und Python denselben fachlichen Abnahmevertrag festlegen, aber Frameworkverhalten getrennt belegen: Bei entzogenem Recht darf ein harmloser Testadapter keine Zustandsänderung am künstlichen Ziel sehen. Dieser Abnahmefall wurde hier für Python 1.27.0 nicht ausgeführt. Die ergänzte .NET-Praxisprobe unten ist ein getrennter Nachweis.


## Python 1.28.0: Ein gespeichertes Tool-Ergebnis ist kein neuer Aufruf

Eine Wetterabfrage liefert ein Ergebnis, aber die nächste Modellanfrage schlägt fehl. Für den Wiederanlauf ist entscheidend, **wer den Gesprächsverlauf verwaltet**. [Microsoft Agent Framework für Python 1.28.0](https://github.com/microsoft/agent-framework/releases/tag/python-1.28.0) trennt zwei Wege:

- **Lokaler Verlauf:** Die Session hält den bereits beantworteten Aufruf samt Ergebnis für den nächsten Versuch fest. Der Modellkontext bekommt das Paar zurück, statt das Werkzeug für denselben aufgezeichneten Aufruf noch einmal auszuführen. Dafür gibt es keinen zusätzlichen Abgleichsrequest an einen Anbieter, der den Verlauf speichert.
- **Verlauf beim Dienst:** Für den geprüften Fehlerpfad sendet das SDK eine zusätzliche Anfrage mit `tool_choice="none"`, um die beim Dienst offenen Tool-Aufrufe zu beantworten. Erst eine akzeptierte Antwort liefert die neue Fortsetzungskennung. Diese Anfrage darf bei der Messung von Fehlerdauer und Modellanfragen nicht mit einem erneuten Tool-Aufruf verwechselt werden. Schlägt auch der Abgleich fehl, ist ein erfolgreicher Abgleich nicht belegt.

[Versionierter Funktionsvertrag](https://github.com/microsoft/agent-framework/blob/6d73938f84f1e5ad0fee6fa404bee2e3956fdd35/docs/specs/004-python-function-calling-loop.md#L433-L475) · [Fehlerpfade im Quellcode](https://github.com/microsoft/agent-framework/blob/6d73938f84f1e5ad0fee6fa404bee2e3956fdd35/python/packages/core/agent_framework/_tools.py#L7072-L7089).

**Selbst ausgeführt am 20.12.2026:** Auf Linux x86_64 mit Python 3.12.16 und dem veröffentlichten Paket `agent-framework-core==1.28.0` bestanden sechs [Upstream-Regressionsfälle](https://github.com/microsoft/agent-framework/blob/6d73938f84f1e5ad0fee6fa404bee2e3956fdd35/python/packages/core/tests/core/test_function_invocation_recovery.py#L84-L119) mit synthetischem Modell und einem harmlosen Lookup-Tool. Streaming und Nicht-Streaming wurden jeweils geprüft: Beim JSON-Rundlauf der Session blieb es bei einem Lookup; der [lokale Verlauf](https://github.com/microsoft/agent-framework/blob/6d73938f84f1e5ad0fee6fa404bee2e3956fdd35/python/packages/core/tests/core/test_function_invocation_recovery.py#L1141-L1165) erzeugte keine zusätzliche Abgleichsanfrage; der [dienstverwaltete Verlauf](https://github.com/microsoft/agent-framework/blob/6d73938f84f1e5ad0fee6fa404bee2e3956fdd35/python/packages/core/tests/core/test_function_invocation_recovery.py#L751-L783) erzeugte eine. Kein echter Anbieter, kein Prozessabsturz, kein .NET-Lauf.

**Grenze für Python und .NET:** Eine serialisierbare Session übersteht den Neustart nur, wenn der Host sie tatsächlich sichert. Wenn ein externes Ziel schon geschrieben hat, das Tool-Ergebnis aber noch nicht dauerhaft feststeht, weiß der nächste Run nicht, ob die Wirkung eingetreten ist. In beiden Sprachen an dieser Grenze dieselbe fachliche Operations-ID verwenden und den Status am Ziel prüfen. Das ist der separate Wiederanlauffall aus [Handbuch Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md), keine allgemeine Genau-einmal-Garantie des SDK.

## .NET 1.29.0: Eine gespeicherte Auto-Freigabe gilt nicht für jede neue Tool-Liste

**Quellenstand:** [.NET-Release 1.29.0](https://github.com/microsoft/agent-framework/releases/tag/dotnet-1.29.0), Commit `05e5fe82a560672d6a04d688e294f5d1732daefc`. Der Standardaufbau des `ChatClientAgent` behandelt eine gemischte Gruppe aus automatisch ausführbaren und freigabepflichtigen Funktionen über getrennte Decorators. Die Anwendung bekommt die tatsächlich freigabepflichtige Funktion zur Entscheidung angezeigt; die andere bleibt als ausstehender, automatisch freigegebener Vorschlag in der Session.

Bei der nächsten Anfrage prüft der [Bypass-Decorator die gespeicherten Vorschläge gegen die aktuelle Tool-Auswahl](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ApprovalNotRequiredFunctionBypassingChatClient.cs#L230-L280). Ist der Name nicht mehr verfügbar oder verlangt er inzwischen eine menschliche Freigabe, wird die alte automatische Entscheidung verworfen. Ein gleichnamiger Ersatz, der weiterhin als freigabefrei registriert ist, wird dagegen nicht allein wegen der ausgetauschten Implementierung ausgeschlossen. Die [Agent-Optionen](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentOptions.cs#L194-L235) dokumentieren, wann der Decorator überhaupt eingebaut wird. Das unterscheidet sich konkret vom oben besprochenen Python-1.27.0-Vertrag; es ist keine Aussage über spätere Python-Versionen oder einen selbst konfigurierten .NET-Client.

### Praxisprobe: Fünf Fortsetzungen bei wechselnder Tool-Policy

Am 24.12.2026 auf Linux x86_64 mit SDK 10.0.404, Runtime 10.0.15 und veröffentlichtem `Microsoft.Agents.AI` 1.29.0 ausgeführt; Paketlock bindet `Microsoft.Extensions.AI` 11.0.1. Der [vollständige Prüfling](../../beispiele/agent-framework-net-tool-policy/README.md) nutzt einen synthetischen `IChatClient`, der zunächst zwei Tool-Vorschläge liefert. Erst nach der Ablehnung der sichtbaren `human_gate`-Freigabe wird dieselbe Session fortgesetzt. Die Wirkung von `write_marker` ist nur ein lokaler Zähler. Die Variante mit Host-Widerruf lässt die Tool-Liste unverändert, aber der Funktionsadapter prüft sein aktuelles fachliches Recht.

| Änderung vor der Fortsetzung | Wirkung des ursprünglichen Tools | Wirkung des Ersatztools | Host verweigert Wirkung |
| --- | ---: | ---: | ---: |
| Keine | 1 | 0 | 0 |
| Gleichnamiges Tool erfordert nun Freigabe | 0 | 0 | 0 |
| Tool aus Katalog entfernt | 0 | 0 | 0 |
| Gleichnamiges weiterhin freigabefreies Ersatztool | 0 | 1 | 0 |
| Fachliches Recht entzogen, Tool-Liste unverändert, Adapter prüft Recht | 0 | 0 | 1 |

Alle fünf Fälle bestanden dreimal, davon zwei Läufe nach `dotnet restore --locked-mode`. Die ausdrücklich abgelehnte `human_gate`-Funktion wurde in keinem Fall ausgeführt. Die Testzählung betrifft tatsächlich aufgerufene synthetische Adapter und keine bloß ausgegebenen Tool-Metadaten. Der Test nutzt nur den nicht streamenden Standardaufbau, keine echte Modellinstanz, keine Netzwerkaktion des Prüflings, keine dauerhafte Session-Speicherung, keinen parallelen Worker und keine Messung von Tokenkosten. Für Wiederaufnahme nach einem Prozessabbruch oder einen anderen Middleware-Aufbau sind eigene Tests nötig.

**Folgerung für den eigenen Host:** Die aktuelle Framework-Einstufung verhindert hier die Ausführung eines inzwischen freigabepflichtigen Werkzeugs. Sie ist aber kein Nachweis unveränderter Funktion oder aktueller fachlicher Berechtigung. Der Ersatz unter identischem Namen ist das Gegenbeispiel. Sichere fachliche Werkzeuge an stabiler Aktionsidentität, Ressource, Version und aktuellem Recht ab, bevor sie eine Wirkung auslösen. Der Adapter entscheidet über das Recht, nicht der Tool-Name oder die alte automatische Freigabe. Bei verteilten Systemen bleibt zusätzlich das Zeitfenster zwischen letzter Prüfung und tatsächlicher Wirkung; siehe [RAG-Widerruf und HTTP-Auslieferungsgrenze](../rag/widerruf-und-http-auslieferungsgrenze.md).


## Praxisprobe: Eine Session ist kein paralleler Turn-Kanal

Ein Assistent mit einer fortlaufenden Unterhaltung kann gleichzeitig zwei Eingaben bekommen, beispielsweise vom Chatfenster und einem Hintergrundauftrag. Selbst wenn alle Funktionen im Agenten nacheinander ausgeführt werden, darf der Host die beiden Agentenläufe für dieselbe Session nicht ungeordnet beginnen. Sonst kann der zweite Lauf den noch nicht abgeschlossenen ersten Turn nicht berücksichtigen.

**Quellenstand 30.12.2026, Microsoft Agent Framework .NET 1.29.0**, Commit `05e5fe82a560672d6a04d688e294f5d1732daefc`. Der [versionierte Session-Vertrag](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/skills/agent-framework-builder-dotnet/references/agent-builder.md#sessions) grenzt gleichzeitige Runs auf einer Session ausdrücklich als nicht unterstützt ab. Vier Ebenen sind zu unterscheiden:

- [AgentSessionStateBag](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI.Abstractions/AgentSessionStateBag.cs#L11-L30) verwendet eine ConcurrentDictionary für den Zugriff auf Schlüssel. Das macht eine darin gespeicherte veränderbare Nachrichtenliste und die ganze Abfolge Lesen–Modellanfrage–Schreiben nicht atomar.
- [InMemoryChatHistoryProvider](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI.Abstractions/InMemoryChatHistoryProvider.cs#L89-L123) liefert die vorhandene Liste und hängt die neuen Request-/Response-Nachrichten an. Der [Agent](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgent.cs#L234-L291) bereitet den Kontext vor, ruft den Client auf und benachrichtigt die Provider am Ende. Die hier getestete Standardkonfiguration übernimmt keine Anwendungssperre für die gesamte fachliche Unterhaltung.
- [AllowConcurrentInvocation](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentOptions.cs#L64-L75) behandelt parallele Funktionsaufrufe innerhalb eines Modellantwortpfads, nicht parallele Agenten-Turns.
- Ein Host muss die zulässige Nebenläufigkeit anhand seiner fachlichen Unterhaltungs- und Auftragsidentitäten steuern. Mehrere verschiedene Sessions sind etwas anderes als mehrere gleichzeitig laufende Fortsetzungen derselben Session.

**Eigene Laufzeitprobe, Linux .NET 10.0.15:** Das [ausführbare C#-Beispiel](../../beispiele/agent-framework-session-concurrency/README.md) verwendet die tatsächlichen SDK-Pakete mit kontrolliertem Fake-IChatClient. A startet nach einer Seed-Unterhaltung und wartet an einem Ereignis. B wird absichtlich noch vor A's Abschluss aufgerufen. Nach dem Ende beider Aufrufe wird die Session über die echte SDK-API serialisiert, im selben Prozess neu eingelesen und die nächste tatsächlich an den Fake übergebene Nachrichtenliste überprüft.

| Profil | B sieht A vor seiner eigenen Antwort? | Reihenfolge nach Wiederöffnen der Session |
| --- | --- | --- |
| Gleiche Session, keine Host-Sperre | Nein, beide sehen nur den vorherigen Seed | Seed, B, A |
| Gleiche Session, AllowConcurrentInvocation = false | Nein, gleicher Gegenfall | Seed, B, A |
| Verschiedene Sessions | Nein, B sieht seinen eigenen Seed | A und B getrennt |
| Gleiche Session, Host-Semaphore während des gesamten Turns | Ja, A hat abgeschlossen | Seed, A, B |

Alle vier Profile bestanden in zwei tatsächlichen Läufen mit byteidentischer Ausgabe. Der reproduzierte Befund ist eine fehlende fachliche Reihenfolge und ein veralteter Eingabekontext im überlappenden Lauf, nicht der Nachweis eines zufälligen Speicherfehlers oder verlorener Nachrichten. Es wurde kein echtes Modell, kein Streaming, keine Werkzeugausführung, keine Datenbank, kein Prozessneustart und keine Leistung unter Last geprüft. Die SDK-Paketversionen sind per Lockfile festgehalten. Kein Python-SDK-Test; seine Implementierung muss separat geprüft werden.

**Was der eigene Host daraus ableiten kann:** Vor einer akzeptierten Fortsetzung den autorisierten Session-Schlüssel auflösen; denselben Schlüssel während Kontextaufbau, Ausführung und bestätigter Zustandsablage koordinieren. Unabhängige Sessions können eigene Slots erhalten. Ein ausschließlich in einem Prozess vorhandenes Semaphor schützt keine zweite Host-Instanz; dort benötigt man einen dauerhaften Eigentums-/Versionsvertrag und eine Wiederanlaufregel. Eine abgebrochene Modellanfrage ist kein Beweis, dass eine externe Tool-Wirkung ausblieb. Der fachliche Task-Store bleibt vom Chatverlauf getrennt, wie [Handbuch Kap. 4.1 Agentenarchitektur](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/04_Agenten_und_Subagenten/01_Agentenarchitektur.md) vorsieht. Ein Hintergrundjob muss nicht im selben Gesprächskontext laufen; der Host kann sein Ergebnis erst nach belegtem Abschluss gezielt in die Unterhaltung übernehmen.


## Praxisprobe: Ein abgebrochener Agent-Stream ist kein bestätigter Chat-Turn

Bei einem Streaming-Chat kann der Benutzer bereits Text gesehen haben, bevor er die Antwort abbricht. Was die Oberfläche angezeigt hat, der endgültige Laufstatus und der später an das Modell übergebene Verlauf sind drei unterschiedliche Zustände.

**Quellenstand 01.01.2027, Microsoft Agent Framework .NET 1.29.0 (Commit 05e5fe82a560672d6a04d688e294f5d1732daefc):** [ChatClientAgentOptions, experimentelle Teilnachrichtenpersistenz](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentOptions.cs#L317-L347) setzt `PersistPartialMessagesOnCancellation` standardmäßig auf false. Eine [Run-Option](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentRunOptions.cs#L69-L75) kann den Agent-Default in beide Richtungen überschreiben. Der [Streamingpfad](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgent.cs#L375-L448) unterscheidet regulären Abschluss von abgefangener Cancellation und Dispose des Enumerators. Die [Best-effort-Teilablage](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgent.cs#L981-L1054) benachrichtigt bei passender Einstellung die Provider mit nicht bereits abgebrochenem Token. Ablagefehler werden dort nicht als neue Fehler anstelle der ursprünglichen Cancellation weitergereicht. Die Cancellation bleibt auch bei erfolgreicher Teilablage ein abgebrochener Run. Nicht jedes Setup benutzt diesen End-of-Run-Pfad: serviceverwaltete Historie, Continuation-/Background-Verträge und Per-Service-Call-Persistenz sind separat einzuordnen. Nicht-Streaming und ein bloß vorzeitiger Break fallen laut Optionsvertrag nicht unter diesen Schalter.

**Ausgeführte SDK-Probe:** Der [C#-Prüfling](../../beispiele/agent-framework-partial-history/README.md) nutzt den tatsächlichen ChatClientAgent und InMemoryChatHistoryProvider, nicht aber ein echtes Modell. Ein synthetischer Client liefert `partial`, danach wird kontrolliert abgebrochen, die Enumeration verlassen oder `-final` geliefert. In jedem Profil wird ein neuer Sessionzustand über die SDK-JSON-API wieder eingelesen und der tatsächlich empfangene Modellkontext der nächsten Anfrage geprüft.

| Agent-Option | Run-Override | Ende | Erhaltene Nachrichten nach Seed | Teilmarker |
| --- | --- | --- | --- | --- |
| false | nicht gesetzt | Cancellation | keine | nein |
| true | nicht gesetzt | Cancellation | draft, partial | ja |
| true | false | Cancellation | keine | nein |
| false | true | Cancellation | draft, partial | ja |
| true | nicht gesetzt | Break ohne Cancellation | keine | nein |
| true | nicht gesetzt | normal | draft, partial-final | nein |

Alle sechs Profile sahen den Teiltext beim Lesen des Streams; der Fake-Iterator wurde in jedem Profil tatsächlich entsorgt. Nur die vier Cancellation-Fälle warfen die erwartete Abbruchausnahme. Linux x64, SDK 10.0.404/Runtime 10.0.15, Locked-Pakete Microsoft.Agents.AI 1.29.0 und Microsoft.Extensions.AI 11.0.1. Nach dem JSON-Rundlauf hatte der experimentelle Marker `agent_framework.partial_response_message` in den zwei positiven Fällen den CLR-Typ `JsonElement` mit booleschem JSON-Wert true. Ein anfänglicher Test, der ausschließlich `value is true` prüfte, erkannte ihn fälschlich nicht. Prüfe deshalb den Inhalt typgerecht und speichere einen eigenen fachlichen Terminalstatus.

Die [Bereinigung der Teilnachrichten](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgent.cs#L1088-L1119) entfernt laut Originalimplementierung nicht durch passende Ergebnisse abgeschlossene Tool-Calls und markiert verbleibende Teilnachrichten. Das ist hier nur quellengeprüft, nicht ausgeführt. Eine fehlende Tool-Call-Nachricht beweist nicht, dass die externe Wirkung ausgeblieben ist.

**Empfehlung:** Trenne an der Hostgrenze sichtbare Teilantwort, bestätigte Sessionablage und fachlichen Status (z. B. Cancelled). Prüfe die gewünschte Anzeige und den Folgekontext getrennt. Erhalte bei externen Aktionen einen eigenen dauerhaften Wirkungsnachweis und prüfe ihn vor einer Wiederholung. Dies ist konsistent mit [Handbuch 4.6 Abbruchbedingungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/04_Agenten_und_Subagenten/06_Abbruchbedingungen.md). Kein Nachweis für Datenbankpersistenz, echten Prozessneustart, Provider-Ausfall, reale Modelle, Tool-Wirkungen oder andere SDK-/Python-Profile.

## Praxisprobe: Terminate ist kein Stoppsignal für alle Tools

Ein Agent erhält eine Modellantwort mit zwei Funktionsvorschlägen: `stop` und `write`. Die erste Funktion setzt `FunctionInvokingChatClient.CurrentContext.Terminate = true`. Jetzt ist zu unterscheiden, ob die übrigen Funktionen noch ausgeführt werden, ob bereits eingetretene Wirkungen bestehen bleiben und ob die Laufzeit eine weitere Modellantwort anfordert. Ein beendeter Tool-Loop ist kein fachlich erfolgreich abgeschlossener Auftrag.

**Quellenstand: 01.01.2027, Microsoft.Extensions.AI 11.0.1**, Commit `1e8c914781cf8378f3bbb547bcb024518a2be74c`. Der [Kontextvertrag](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/FunctionInvocationContext.cs#L71-L87) beschreibt `Terminate` als Ende der weiteren Aufrufschleife; nachfolgende Funktionen derselben Iteration können ebenfalls betroffen sein. Der [konkrete Processor](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.AI/Common/FunctionInvocationProcessor.cs#L62-L101) unterscheidet zwei Wege: seriell bricht er nach einem Terminate-Ergebnis die Schleife ab; parallel wartet er mit `Task.WhenAll` auf die Ergebnisse der angebotenen Funktionsaufrufe. Der [Batch-Client](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/FunctionInvokingChatClient.cs#L405-L435) und [Streaming-Client](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/src/Libraries/Microsoft.Extensions.AI/ChatCompletion/FunctionInvokingChatClient.cs#L674-L704) geben bereits erzeugte Funktionsresultate zurück, bevor sie die Iteration verlassen. Die [Upstream-Regressionsprüfungen](https://github.com/dotnet/extensions/blob/1e8c914781cf8378f3bbb547bcb024518a2be74c/test/Libraries/Microsoft.Extensions.AI.Tests/ChatCompletion/FunctionInvokingChatClientTests.cs#L1340-L1510) unterscheiden auch den Fall einer werfenden Funktion. Die Originaltests wurden hier gelesen, nicht ausgeführt.

**Eigene ausgeführte Gegenprobe:** Der tatsächliche .NET-Wrapper läuft direkt mit einem künstlichen `IChatClient`, ohne Agent Framework Host oder realen Modellserver. Die Modellantwort enthält immer zwei fest bezeichnete Call-IDs. Bei paralleler Ausführung warten beide Funktionen auf kontrollierte Signale: `stop` setzt das Bit erst, wenn `write` eingetreten ist, und `write` entscheidet über die Wirkung erst, nachdem `stop` das Signal gesetzt hat. Die simulierte Wirkung ist ausschließlich ein Prozesszähler. Der getrennte Host-Gate-Fall prüft einen künstlichen Widerruf vor Inkrementierung; er verwendet denselben Batch und dasselbe Terminate-Bit wie die ungeschützte Variante.

| Profil (Batch und Stream) | Modellanfragen | `write` betreten | Wirkungen | Ablehnungen | zurückgegebene Resultat-IDs | finaler Text |
| --- | ---: | ---: | ---: | ---: | --- | --- |
| Seriell: stop zuerst | 1 | 0 | 0 | 0 | stop-id | nein |
| Seriell: stop zuletzt | 1 | 1 | 1 | 0 | stop-id, write-id | nein |
| Parallel: stop | 1 | 1 | 1 | 0 | stop-id, write-id | nein |
| Parallel: stop und Host-Gate | 1 | 1 | 0 | 1 | stop-id, write-id | nein |
| Parallel: kein Terminate | 2 | 1 | 1 | 0 | stop-id, write-id | ja |

Die beiden tatsächlichen SDK-Pfade liefern denselben Befund. Gerade im ersten Fall bleiben beide vorgeschlagenen Call-IDs in der Ausgabe vorhanden, aber nur `stop-id` besitzt ein Resultat. Der fehlende Resultat-Eintrag ist in diesem exakt kontrollierten Test durch **Nichtausführung** erklärt; er ist kein generischer Beweis, dass eine fremde oder unterbrochene Aktion unwirksam blieb. Ebenso enthält das parallele Host-Gate ein `write-id`-Resultat mit explizitem Ablehnungstext, obwohl keine Wirkung stattfand. Erst im Fall ohne Terminate erhält der künstliche Client beide Resultate in einer zweiten Anfrage und liefert `final`.

**Ausführung und Beleggrenze:** [Probe mit Code, Lockfile und Sollausgabe](../../beispiele/function-termination-batch/README.md), .NET SDK 10.0.404 / Runtime 10.0.15 Linux x64, Locked Restore und Release-Build ohne Warnungen/Fehler; zehn Fälle je vollständigem Lauf, zweimal identische Ausgabe vor Veröffentlichung. Der Vergleich betrifft tatsächlich ausgeführte SDK- und Adapterlogik. Eine Python-Emulation desselben .NET-Processors wäre kein zusätzlicher Nachweis; daher hier nur C#. Nicht geprüft: echte Modell-/HTTP-Ausführung, tatsächliche externe oder dauerhafte Tool-Wirkung, Ausnahme-/Timeout-/Token-Cancellation-Pfade, Agent-Framework-Session, Latenz, produktive Policy oder andere Sprach-SDKs.

**Konsequenz für den Host:** Protokolliere vorgeschlagene, betretene, abgelehnte und fachlich wirksame Aufrufe getrennt. Prüfe Rechte und Budget vor jedem folgenreichen Aufruf erneut, auch nach einer Abbruchentscheidung. Verwende bei externen Schreiboperationen eine geeignete atomare oder revisionsgebundene Zielprüfung, wo möglich, und speichere den echten Wirkungsstatus. Das kontrollierte In-Memory-Gate ist keine allgemeine atomare Autorisierung. Ein serialisierter Batch kann nachfolgende Aufrufe vermeiden, aber keine vorherige Wirkung zurücknehmen; parallele Arbeit benötigt eigene koordinierte Abbruch- und Wirkungsgrenzen. Das ist konsistent mit [Handbuch 4.6 Abbruchbedingungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/04_Agenten_und_Subagenten/06_Abbruchbedingungen.md); dort bleiben Controller und tatsächlicher Zielstatus getrennt. Kein Handbuchtext geändert.
