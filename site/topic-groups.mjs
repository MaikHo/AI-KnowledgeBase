// Article IDs select a menu group; canonical paths and categories are unchanged.
const groups = {
  agentic: {
    'Einstieg & Orientierung': 'einstieg-zum-ausprobieren handbuch-quellenreview themenlandkarte-dotnet vibe-coding-agentic-engineering vibe-coding-agentic-engineering-grundlagen',
    'Workflows & Wiederanlauf': 'channel-trywrite-auftragsannahme claude-software-factory-flk crash-nach-ziel-commit design-patterns-maf-planner-writer ereignisgesteuerte-agenten-fortsetzbare-aufgaben factory-rust-daemon-herdr n8n-workflows-kein-agent-host openai-agents-sdk-zustandsgrenzen opencode-autonomer-langlauf retry-frist-und-idempotenz smolagents-run-und-effektnachweis sqlite-claim-erst-nach-commit tabellen-eingang-ist-kein-atomarer-claim workflow-checkpoints',
    'Kontext & Ressourcen': 'context-engineering-abruf-auslagerung-kompaktierung executorch-export-und-backend-nachweis kontext-und-run-budgets openwiki-code-doku platos-key-modellaktivierungen',
    'Werkzeuge, Grenzen & Freigaben': 'coding-harness-erinnerung-nachweis-freigabe externe-sandboxes-coding-agenten freehand-harness-vorgaben-und-sicherheit freigaben-einmalig-dotnet llmon-n8n-eingabe-ausgabe-autorisierung tool-calling-kleine-modelle',
    'Tests, Evals & Reviews': 'agenten-evals-tracing-dotnet aspnet-review-abnahme avalonia-one-shots-ui-abnahme ci-reproduktion-und-fixnachweis deployment-nachweis hugging-face-notebooks-versuchsnachweis lerobot-episoden-und-agenten-replay openai-cookbook-tool-eval-python-und-csharp',
  },
  dotnet: {
    'UI & Avalonia': 'avalonia-headless dispatcher-abbruch-und-veraltete-ergebnisse',
    'Datenbanken & Hintergrundaufgaben': 'agent-framework-tool-aufrufe-und-freigaben postgresql-auftragsaufnahme-mit-do-select postgresql-lease-zeit-nach-zeilensperre postgresql-quittung-primary-replikat postgresql-transactional-outbox postgresql-worker-skip-locked-und-leases signalr-reconnect-ist-keine-inbox sqlite-wal-checkpoint-und-lesesnapshot timeout-ist-kein-worker-stopp',
    'Lokale Modelle & Inferenz': 'accelerate-geraeteplatzierung dotnet-inferenz-admission-limiter llamasharp-lokale-inferenz lokale-inferenz-prefill-und-kv-cache modellartefakte-hugging-face-hub onnx-runtime-execution-provider-nachweis openai-dotnet-lokaler-chat-adapter vllm-aspire-lokale-inferenz-und-pdf',
    'ML, Daten & Auswertung': 'datensatz-revision-und-streaming-replay datensatzvorschau-und-vollstaendigkeit ml-inferenz-latenz-und-auditaufwand mlnet-gruppensplit-vorverarbeitung mlnet-klassifikation mlnet-onnx-entscheidungsschwelle mlnet-onnx-serving-schema selektive-labels-modellvergleich timm-onnx-bildvorverarbeitung',
    'Audio, Bilder & Bots': 'diffusers-lokaler-bildworker discord-werkbank-lokaler-ollama-bot lokaler-sprachkanal-fuer-agenten open-tts-leaderboard-deutsche-sprachausgabe speech-to-speech-unterbrechung-und-wiedergabe whisper-deutsche-transkription-abnehmen',
    'Build & Veröffentlichung': 'dotnet-publish-artefaktnachweis',
  },
};

export function groupArticles(category, articles) {
  if (category === 'http') {
    const tools = [['postman', 'Postman'], ['bruno', 'Bruno'], ['http-toolkit', 'HTTP Toolkit']];
    const assigned = new Set();
    const groups = tools.map(([path, title]) => {
      const prefix = 'wissen/http/'+path;
      const members = articles.filter(a => a.slug === prefix || a.slug.startsWith(prefix+'/'));
      for (const article of members) assigned.add(article);
      return { title, articles: members };
    });
    const direct = articles.filter(a => !assigned.has(a));
    return [{title:'Einstieg und Praxis', articles:direct}, ...groups].filter(group => group.articles.length);
  }
  const definition = groups[category];
  if (!Object.hasOwn(groups, category)) return [];
  const groupFor = new Map();
  const buckets = Object.entries(definition).map(([title, ids]) => {
    const bucket = { title, articles: [] };
    for (const id of ids.split(' ')) {
      if (groupFor.has(id)) throw new Error('Doppelte Menüzuordnung: ' + id);
      groupFor.set(id, bucket);
    }
    return bucket;
  });
  const fallback = { title: 'Weitere Artikel', articles: [] };
  for (const article of articles) {
    const id = article.slug.split('/').at(-1);
    (groupFor.get(id) ?? fallback).articles.push(article);
  }
  return [...buckets, fallback].filter((group) => group.articles.length);
}
