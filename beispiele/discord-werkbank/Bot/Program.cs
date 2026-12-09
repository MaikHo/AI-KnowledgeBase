using Discord;
using Discord.WebSocket;
using System.Net.Http.Json;
using System.Text.Json;

var token = Required("DISCORD_BOT_TOKEN");
var guildId = RequiredId("DISCORD_GUILD_ID");
var channelId = RequiredId("DISCORD_CHANNEL_ID");
var ownerId = RequiredId("DISCORD_ALLOWED_USER_ID");
var model = Required("OLLAMA_MODEL");

using var http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false })
{
    BaseAddress = new Uri("http://127.0.0.1:11434/"),
    Timeout = TimeSpan.FromSeconds(60),
    MaxResponseContentBufferSize = 64 * 1024
};
using var slot = new SemaphoreSlim(1);
using var discord = new DiscordSocketClient(new DiscordSocketConfig
{
    GatewayIntents = GatewayIntents.Guilds
});
var registered = false;

discord.Ready += async () =>
{
    if (registered) return;
    try
    {
        var guild = discord.GetGuild(guildId)
            ?? throw new InvalidOperationException("Bot ist nicht im gewählten Server.");
        var command = new SlashCommandBuilder()
            .WithName("frage")
            .WithDescription("Eine Frage an das lokale Modell")
            .AddOption("text", ApplicationCommandOptionType.String, "Deine Frage",
                isRequired: true, minLength: 1, maxLength: 1000)
            .Build();
        await guild.CreateApplicationCommandAsync(command);
        registered = true;
        Console.WriteLine("Testbefehl registriert.");
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Registrierung fehlgeschlagen: {ex.GetType().Name}");
    }
};

discord.SlashCommandExecuted += command =>
{
    // Modelllauf nicht auf dem Discord-Gateway-Handler abwarten.
    _ = Task.Run(() => HandleAsync(command));
    return Task.CompletedTask;
};

await discord.LoginAsync(TokenType.Bot, token);
await discord.StartAsync();
await Task.Delay(Timeout.InfiniteTimeSpan);

async Task HandleAsync(SocketSlashCommand command)
{
    if (command.CommandName != "frage") return;
    try
    {
        if (command.GuildId != guildId || command.ChannelId != channelId || command.User.Id != ownerId)
        {
            await command.RespondAsync("Hier ist dieser Befehl nicht freigegeben.", ephemeral: true);
            return;
        }

        string? input = command.Data.Options.FirstOrDefault(x => x.Name == "text")?.Value as string;
        if (input is null || string.IsNullOrWhiteSpace(input) || input.Length > 1000)
        {
            await command.RespondAsync("Bitte 1 bis 1.000 Zeichen eingeben.", ephemeral: true);
            return;
        }

        if (!await slot.WaitAsync(0))
        {
            await command.RespondAsync("Das Modell bearbeitet schon eine Anfrage.", ephemeral: true);
            return;
        }

        string reply;
        try
        {
            await command.DeferAsync(ephemeral: true);
            try
            {
                reply = await AskAsync(http, model, input);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException
                                       or JsonException or InvalidDataException)
            {
                Console.Error.WriteLine($"Modellanfrage fehlgeschlagen: {ex.GetType().Name}");
                reply = "Das lokale Modell ist gerade nicht verfügbar oder lieferte keine fertige Antwort.";
            }
        }
        finally
        {
            slot.Release();
        }

        await command.FollowupAsync(ForDiscord(reply), ephemeral: true,
            allowedMentions: AllowedMentions.None);
    }
    catch (Exception ex)
    {
        // Keine URLs, Prompts, Antworttexte oder Secrets in Logs.
        Console.Error.WriteLine($"Discord-Antwort fehlgeschlagen: {ex.GetType().Name}");
    }
}

static async Task<string> AskAsync(HttpClient client, string model, string input)
{
    using var response = await client.PostAsJsonAsync("api/chat", new
    {
        model,
        stream = false,
        options = new { num_ctx = 4096, num_predict = 240 },
        messages = new object[]
        {
            new { role = "system", content = "Antworte kurz auf Deutsch. Du hast keine Werkzeuge." },
            new { role = "user", content = input }
        }
    });
    response.EnsureSuccessStatusCode();
    using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    var root = doc.RootElement;
    if (root.ValueKind != JsonValueKind.Object
        || !root.TryGetProperty("done", out var done) || done.ValueKind != JsonValueKind.True
        || !root.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object
        || !message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.String
        || string.IsNullOrWhiteSpace(content.GetString()))
        throw new InvalidDataException("Keine fertige Textantwort.");
    return content.GetString()!;
}

static string ForDiscord(string text)
{
    const int limit = 1800;
    if (text.Length <= limit) return text;
    var cut = limit - 1;
    if (char.IsHighSurrogate(text[cut - 1])) cut--;
    return text[..cut] + "…";
}

static string Required(string name) =>
    Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
        ? value : throw new InvalidOperationException($"{name} ist nicht gesetzt.");

static ulong RequiredId(string name) =>
    ulong.TryParse(Required(name), out var id) && id != 0
        ? id : throw new InvalidOperationException($"{name} muss eine Discord-ID sein.");
