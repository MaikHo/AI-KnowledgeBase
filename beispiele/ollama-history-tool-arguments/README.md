# Ollama: historische Tool Calls mit leeren Argumenten

Diese Probe ruft den **tatsächlichen** `openai.FromChatRequest` aus zwei unveränderten Ollama-Quellständen auf. Sie baut weder Ollama-Server noch Modell, sendet keine HTTP-Anfrage und führt keine Tools aus. Synthetischer Chatverlauf: Nutzer, früherer Assistant-Tool-Call, frühere Tool-Antwort mit derselben ID. Zusätzlich wird eine Werkzeugdefinition mit einem erforderlichen Statusfeld mitgegeben.

## Reproduzieren

Voraussetzungen: Git, Go **1.26.12**, Internet für den initialen Quell- und Go-Modulbezug. Die beiden Git-Checkouts gehören in ein neues temporäres Verzeichnis, nicht in eine vorhandene Ollama-Installation. `-mod=readonly` verhindert Änderungen am Modulmanifest; Go kann benötigte gelockte Module abrufen. Für die eigentliche Probe braucht es weder API-Key noch Modellgewichte.

Vom Stamm der geklonten AI-KnowledgeBase:

```sh
probe="$PWD/beispiele/ollama-history-tool-arguments/history_replay_test.go"
work=$(mktemp -d)
for v in 25 26; do
  git clone --depth=1 --branch "v0.40.$v" https://github.com/ollama/ollama.git "$work/ollama$v"
  git -C "$work/ollama$v" rev-parse HEAD
  cp "$probe" "$work/ollama$v/openai/knowledgebase_history_replay_test.go"
  (cd "$work/ollama$v" && KB_OLLAMA_VERSION="0.40.$v" CGO_ENABLED=0 GOTOOLCHAIN=local \
    go test -mod=readonly ./openai -run '^TestKnowledgeBaseHistoryReplay$' -count=1 -v)
done
```

Verifiziere die beiden Commits vor Ausführung: `8a71c43b48a2f3adc89651b62d0ee95060f08cea` (0.40.25) und `e26e8ad74e547a85e3c723c7410cee2ffe87cedf` (0.40.26). Der erwartete Unterschied ist in den Assertions festgelegt; 12/12 Fälle je Version müssen passieren. `accepted history` bedeutet allein, dass der Konverter die historischen Nachrichten mit korrelierten IDs übergibt. Es ist kein Ausführungs- oder Autorisierungsnachweis. Das erforderliche Feld `status` bleibt in den entsprechenden Negativkontrollen absichtlich aus.

Die Probe ist eigener Testcode gegen die öffentlichen Originalimplementierungen; die Quellstände werden nicht mitgeliefert. Siehe [Fachartikel](../../wissen/lokal/openai-python-lokale-api-vertraege.md#ollama-v04026-leere-argumente-im-verlauf-sind-kein-validierter-tool-aufruf).
