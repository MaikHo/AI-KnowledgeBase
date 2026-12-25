---
title: "Die Discord-Werkbank: Ein privater C#-Bot mit lokalem Ollama"
kind: guide
updated: 2026-12-25
tags: [discord, dotnet, ollama, local-llm, gateway]
---

# Die Discord-Werkbank: Ein privater C#-Bot mit lokalem Ollama

Freitagabend, privater Discord-Server: `/frage text: Erklär mir in drei Sätzen, wann sich ein Record in C# lohnt.` Der Bot quittiert die Anfrage, dein Rechner rechnet, und die Antwort erscheint nur bei dir. **Kein Hugging-Face-Token, keine gehostete Modell-API und kein offener Ollama-Port.** Discord bleibt trotzdem ein externer Dienst: Prompt und Antwort laufen über Discord. Für vertrauliche Inhalte ist diese Werkbank nicht gedacht.

## Was die Hugging-Face-Bots wirklich machen

Untersucht am Commit `9c7c02df243f51c1e7e0bc92ffa766b969cfa314` (23.09.2026), nicht anhand von Werbetext oder Verfügbarkeit der alten Bots.

| Beispiel | Im Quellcode gefunden | Was ich für privat übernehmen würde |
| --- | --- | --- |
| CodeLlama | Hybrid-Command startet einen Discord-Thread. Die Logik bindet Thread und Nutzer an einen Verlauf in lokalen JSON-Dateien; der Gradio-Aufruf verwendet einen gehosteten Space. Das Projekt nutzt einen Executor für blockierende Arbeit, wartet an einer Stelle aber aktiv in einer leeren Schleife. [1] | Kanal und Inferenz entkoppeln. Nicht mit Thread-Memory, breiten Gateway-Intents oder aktivem Polling anfangen. |
| Falcon 180B | Gradio-Space als Backend, Thread-Fortsetzung und eigener Hinweis bei überlastetem Dienst. Der Verlauf wird über eine Gradio-Sitzung fortgeführt. [2] | Ein verständliches „gerade beschäftigt“ ist besser als unbegrenzte Warteschlangen. Sitzungszustand nicht ungeprüft an den Bot übertragen. |
| DeepFloyd IF | Discord-Buttons wählen Kandidaten und stoßen getrennte Upscale-Stufen an. Inferenz beim Space, Ergebnisdateien zurück in Discord. [3] | Später eine explizite Vorschau vor einem teuren Bildjob. Besitzer, Job-ID und erlaubte Aktion serverseitig binden, nicht aus Button-Daten oder Modelltext ableiten. |

Die Release-/Deploy-Frage ist von der Idee getrennt: Die README beschreibt einen Space als Bot-Host, das Repository enthält Sync-Workflows, und die Beispiele referenzieren weitere Spaces als Inferenz-Endpunkte. Das beweist keinen aktuellen Betrieb. Im geprüften Repository-Baum war keine Lizenzdatei erkennbar. Öffentliche Sichtbarkeit ist keine Freigabe zur Weiterverwendung; hier wird das Muster beschrieben, nicht der Upstream-Code übernommen. [1–4]

## Aufbau: Discord als Eingang, Modell auf demselben Rechner

```text
/frage in Discord
  → ausgehende Gateway-Verbindung des C#-Bots
  → Serverseite prüft Server-ID + Kanal-ID + Benutzer-ID
  → sofortige private Quittung über Discords Interaktions-API
  → ein Inferenz-Slot → POST http://127.0.0.1:11434/api/chat
  → kurze Textantwort ohne Pings → private Discord-Antwort
```

Der Bot nutzt das Gateway zum Empfang und Discords HTTP-API zur Antwort. **Kein öffentlich erreichbarer Webhook, kein Domainname und keine Router-Portfreigabe.** Ein per HTTP zugestellter Interactions Endpoint wäre eine Alternative mit HTTPS und Discord-Signaturprüfung, aber für einen ersten privaten Bot unnötig. Slash-Commands liefern den bewusst eingegebenen Text; das Beispiel beobachtet keine normalen Nachrichten und benötigt kein privilegiertes `MESSAGE_CONTENT`-Intent. Discord verlangt eine erste Antwort innerhalb von drei Sekunden; ein rechtzeitiges Defer lässt innerhalb des dokumentierten Token-Fensters von 15 Minuten eine spätere Antwort zu. Der Modelltimeout bleibt im Beispiel bewusst deutlich darunter. [5–8]

## In kleinen Schritten nachbauen

1. **Nur ein eigener Testserver.** Im [Discord Developer Portal](https://discord.com/developers/applications) eine eigene Application mit Bot anlegen. Serverinstallation mit `bot` und `applications.commands` verwenden; keine User-Installation für diese Probe und kein Administratorrecht. Privilegierte Intents ausgeschaltet lassen. Den Bot ausschließlich auf den eigenen Testserver installieren. Im Discord-Entwicklermodus Server-, Kanal- und eigene Benutzer-ID kopieren. Der Bot registriert `/frage` nur für diese Guild. [5–7]
2. **Ollama auf demselben Rechner.** Ein bereits lokal vorhandenes, für diesen Zweck freigegebenes Modell auswählen; `ollama list` zeigt den exakten Modellnamen. Das Beispiel nimmt keine Modell-ID, keinen Provider und keinen URL aus dem Prompt entgegen. Ollama unter Loopback belassen. Liegt Ollama auf einem anderen Rechner, ist dafür ein bewusst konfigurierter privater oder authentifizierter Pfad nötig; nicht einfach Port 11434 im Internet öffnen. [8]
3. **Beispiel starten.** Das [.NET-10-Beispiel](../../beispiele/discord-werkbank/Bot/Program.cs) verwendet [Discord.Net.WebSocket 3.20.2](https://www.nuget.org/packages/Discord.Net.WebSocket/3.20.2) und HttpClient. Setze die Discord-IDs und den Modellnamen als Prozessumgebung und reiche das Token aus dem eigenen Secret Store oder verdeckt für diese Terminalsitzung ein. Niemals Token als Klartext in eine Befehlszeile, Log, Repository-Datei oder Chat kopieren.

   Bash, ab Repository-Wurzel:

   ```bash
   export DISCORD_GUILD_ID='<server-id>'
   export DISCORD_CHANNEL_ID='<kanal-id>'
   export DISCORD_ALLOWED_USER_ID='<deine-benutzer-id>'
   export OLLAMA_MODEL='<exakter-name-aus-ollama-list>'
   read -rs -p 'Discord-Bot-Token: ' DISCORD_BOT_TOKEN; printf '\n'
   export DISCORD_BOT_TOKEN
   dotnet restore beispiele/discord-werkbank/Bot --locked-mode
   dotnet run --project beispiele/discord-werkbank/Bot --no-restore
   # Nach Beenden des Bots:
   unset DISCORD_BOT_TOKEN
   ```

   Unter Windows in PowerShell dieselben vier Konfigurationswerte per `$env:NAME = 'wert'` setzen, das Token über `$env:DISCORD_BOT_TOKEN = Read-Host -MaskInput 'Discord-Bot-Token'` einlesen (PowerShell 7) und die beiden `dotnet`-Befehle unverändert ausführen. Nach dem Beenden: `Remove-Item Env:DISCORD_BOT_TOKEN`. Umgebungsvariablen sind für die kurze Probe nur ein Übergabekanal, kein Secret Store.

4. **Probe, bevor du jemanden einlädst.** Frage im Testkanal, ob es bei C# einen Unterschied zwischen Klasse und Record gibt. Kontrolliere die private Quittung und die fertige Antwort. Stelle danach in einem falschen Kanal dieselbe Frage und kontrolliere, dass **kein** Ollama-Request ankommt. Versuche anschließend zwei schnelle Anfragen und stoppe einmal den Modellserver. Die Fehlermeldung darf weder Prompt noch Token noch interne URL enthalten. Nicht nach dem ersten Erfolg automatisch an weitere Server verteilen.

## Was im Starter begrenzt ist und was nicht

- **Rechte:** Autorisierung erfolgt vor dem HTTP-Aufruf anhand der von Discord gelieferten IDs. Das Modell hat keine Shell, keine Tools und keine Datei- oder Moderationsrechte. Bot-Ausgaben erlauben keine Pings. Ephemeral begrenzt, wer die Antwort in Discord sieht; es verhindert nicht die Verarbeitung durch Discord.
- **Ressourcen:** 1.000 UTF-16-Codeeinheiten Eingabe, ein zugelassener Modelllauf ohne Modell-Warteschlange, 60 Sekunden HTTP-Timeout, 64 KiB Antwortpuffer, Ollama-Optionen `num_ctx = 4096` und `num_predict = 240`. Das sind Werte für den Starter, **keine gemessene Kapazitätsgrenze**. Ein HTTP-Timeout garantiert nicht, dass die Runtime die Inferenz in derselben Sekunde beendet. Für einen geteilten Rechner gehören später GPU-Last, Serverabbruch und Rate Limits in eine eigene Abnahme. [8–9]
- **Zustand:** Kein persistenter Verlauf und kein automatisches Wiederholen. Ein überlasteter Bot antwortet bewusst mit „beschäftigt“. Für längere oder teurere Bildjobs später einen getrennten Worker, eine echte begrenzte Queue, Job-IDs und einen Abbruchstatus ergänzen; siehe [Diffusers-Vertiefung](diffusers-lokaler-bildworker.md). Erst danach Discord-Buttons für Vorschau/Bestätigung ergänzen.
- **Wartung:** Nur die WebSocket-Clientbibliothek ist direkt eingebunden, nicht das vollständige Interactions Framework. Pakete und Modellrevision pinnen, bei Updates neu prüfen; den privaten Bot nicht mit dem historischen Beispiel-Deployment koppeln.

## Was tatsächlich geprüft wurde

Linux x64, .NET SDK 10.0.404: Locked Restore mit NuGet Audit und Release-Build **0 Fehler, 0 Warnungen**. Die mitgelieferte Probe `dotnet run --project beispiele/discord-werkbank/Probe -c Release` ruft die Hilfsfunktionen des kompilierten Beispiels auf; der HTTP-Handler ist synthetisch und baut keine Verbindung auf. **8/8 Prüfungen:** korrekter Request und fertige Antwort, HTTP 503, ungültiges JSON, `done=false`, leerer Text, fehlender Abschlussstatus, zu große HTTP-Antwort sowie UTF-16-sicheres Kürzen einer langen Antwort. Keine echte Bot-Anmeldung, kein tatsächliches Discord-Defer, keine Ollama-Inferenz und kein Deployment durchgeführt. Die manuelle Discord-Abnahme aus Schritt 4 bleibt offen.

## Python: derselbe Chat-Vertrag ohne zusätzliche Agentenrechte

Wer Python statt C# verwendet, benötigt für einen reinen Chat weder MCP noch RAG, eine Datenbank oder ein Agenten-Framework. Die [isolierte Python-Probe](../../beispiele/discord-werkbank/python/chat_contract.py) prüft Nutzer, Server und Kanal vor dem ersten Transportaufruf. Der fest konfigurierte Modellname und genau eine Benutzerfrage werden in den Request geschrieben; keine Historie, Dateien, Benutzer-ID, Secrets oder Tool-Definitionen. Das Modell darf keine zusätzlichen Aktionen auslösen.

Der Discord-Adapter kann mit [discord.py](https://discordpy.readthedocs.io/en/stable/interactions/api.html) aufgebaut werden. Ein Slash-Command prüft zunächst die IDs und Eingabelänge, reserviert einen Inferenz-Slot ohne Warteschlange und quittiert dann sofort mit `await interaction.response.defer(ephemeral=True, thinking=True)`. Erst anschließend startet er die Modellanfrage. Ein blockierender HTTP-Aufruf gehört nicht in den asyncio-Eventloop; bei einem Thread-Adapter muss dessen tatsächliches Ende separat vom Timeout der wartenden Coroutine betrachtet werden. Die Antwort wird mit `interaction.followup.send(..., ephemeral=True, allowed_mentions=discord.AllowedMentions.none())` zurückgegeben. Bei einem Fehler nur eine allgemeine Fehlermeldung senden, keine Request-Inhalte. Das ist eine Adapter-Skizze, kein ausgeführter Bot.

Die hier getestete Transport-Schnittstelle erhält ausschließlich den JSON-Body. Eine spätere HTTP-Implementierung muss ihre Zieladresse unabhängig vom Prompt fest konfigurieren, Redirects und unbeabsichtigte Proxys unterbinden, endliche Timeouts und ein Byte-Limit bereits beim Lesen erzwingen. Im Beispiel wird das Limit zusätzlich beim Parsen geprüft; das ersetzt keinen begrenzten HTTP-Leser. Die Antwort wird nur bei `done: true`, normalem Abschluss (wenn ein Grund geliefert wird), einer Assistant-Nachricht ohne Tool-Aufrufe und nichtleerem Text akzeptiert. `done_reason: length` wird bewusst nicht als vollständiger Erfolg gewertet. Auch die Ausgabegrenze von 1.800 UTF-16-Codeeinheiten wird geprüft. Diese strengere Antwortvalidierung ist in dieser Python-Probe umgesetzt; sie ist kein Nachweis einer identischen C#-Implementierung.

**Datengrenze:** Selbst ohne MCP, Dateien und Verlauf verlassen der eingegebene Text und die Modellantwort beim Discord-Chat den lokalen Rechner. Ephemeral begrenzt die Sichtbarkeit in Discord, ist aber keine Ende-zu-Ende-Verschlüsselung. Wer keinerlei Daten an einen externen Dienst übermitteln darf, braucht einen ausschließlich lokal bzw. privat erreichbaren Client statt Discord.

**Reproduzieren** (Python 3.10 oder neuer, keine Zusatzpakete):

```bash
cd beispiele/discord-werkbank/python
python3 -m unittest -v
```

Acht synthetische Tests prüfen den Payload, abgewiesene Identitäten und Eingaben ohne Transportaufruf, unvollständige Antworten, Längenabbruch, unzulässige Nachrichten, Byte-Limit/ungültiges JSON und Unicode-sicheres Kürzen. Kein Discord-Token, kein Netztransport, keine tatsächliche Modellinferenz und kein Deployment sind Teil dieses Prüfsatzes. Die Discord-Antwortfristen folgen der [offiziellen Interactions-Dokumentation](https://docs.discord.com/developers/interactions/receiving-and-responding); die Request-Felder folgen der [Ollama Chat-API](https://docs.ollama.com/api/chat).

## Grundlagen im Technischen Handbuch

- [6.6 Berechtigungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/06_Berechtigungen.md): Sichtbarkeit ist keine Autorisierung. Im Beispiel ist die Command-Registrierung getrennt von der Prüfung des konkreten Servers, Kanals und Aufrufers.
- [10.3 Secrets](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/10_Sicherheit_und_Governance/03_Secrets.md): Das Bot-Token gehört ausschließlich zum Discord-Adapter und nicht in den Modellrequest. Das Kapitel benennt auch die Grenzen der Übergabe per Umgebungsvariable.
- [10.5 Datenschutz und Lizenzen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/10_Sicherheit_und_Governance/05_Datenschutz_und_Lizenzen.md): Den gesamten Datenweg betrachten. Lokal ist hier nur die Modellinferenz, nicht der Kommunikationskanal.

## Kommentierte Quellen

1. [Hugging Face: CodeLlama-Adapter](https://github.com/huggingface/discord-bots/blob/9c7c02df243f51c1e7e0bc92ffa766b969cfa314/codellama/codellama.py): Hybrid-Command, Gradio-Delegation und Thread-Verlauf am geprüften Commit.
2. [Hugging Face: Falcon-Adapter](https://github.com/huggingface/discord-bots/blob/9c7c02df243f51c1e7e0bc92ffa766b969cfa314/falcon180b/falcon180b.py): Sitzung und Überlastantwort.
3. [Hugging Face: DeepFloyd-Adapter](https://github.com/huggingface/discord-bots/blob/9c7c02df243f51c1e7e0bc92ffa766b969cfa314/deepfloydif/deepfloydif.py): Discord-Buttons für nachgelagerte Upscale-Operationen.
4. [Upstream-Baum mit README](https://github.com/huggingface/discord-bots/tree/9c7c02df243f51c1e7e0bc92ffa766b969cfa314) und [GitHub: Lizenzierung öffentlicher Repositorys](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository): öffentlichen Code nicht mit lizenzierter Übernahme verwechseln.
5. [Discord: Application Commands](https://docs.discord.com/developers/interactions/application-commands): Server-/globale Registrierung, Optionen und Installationsgrenzen.
6. [Discord: Receiving and Responding](https://docs.discord.com/developers/interactions/receiving-and-responding): Antwortfristen, Defer, Ephemeral-Flags und Mention-Filter.
7. [Discord: Gateway](https://docs.discord.com/developers/events/gateway) und [Discord.Net: SocketCommandBase](https://docs.discordnet.dev/api/Discord.WebSocket.SocketCommandBase.html): Zustellung, Intents und verwendete SDK-Methoden.
8. [Ollama Chat-API](https://docs.ollama.com/api/chat) und [Local FAQ](https://docs.ollama.com/faq): lokale Anbindung, Payload und Betriebsgrenzen.
9. [Discord: Rate Limits](https://docs.discord.com/developers/topics/rate-limits): Chat-Provider-Ratenlimit und eigenes Inferenzbudget nicht vermischen.
