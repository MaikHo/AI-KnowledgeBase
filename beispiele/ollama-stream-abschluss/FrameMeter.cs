using System.Text.Json;

sealed record Sample(long? Thinking, long? Tool, long? Text, int? Usage);

sealed class FrameMeter(Func<long> timestamp)
{
    public Sample Value { get; private set; } = new(null, null, null, null);
    public long Timestamp() => timestamp();

    public void Observe(JsonElement frame, long at)
    {
        if (!frame.TryGetProperty("message", out var message)) return;
        Value = Value with
        {
            Thinking = Value.Thinking ?? (HasText(message, "thinking") ? at : null),
            Tool = Value.Tool ?? (message.TryGetProperty("tool_calls", out var tools)
                && tools.GetArrayLength() > 0 ? at : null),
            Text = Value.Text ?? (HasText(message, "content") ? at : null)
        };
    }

    public void Complete(JsonElement frame)
    {
        if (frame.TryGetProperty("eval_count", out var count)
            && count.ValueKind == JsonValueKind.Number && count.TryGetInt32(out int tokens))
            Value = Value with { Usage = tokens };
    }

    private static bool HasText(JsonElement message, string field) =>
        message.TryGetProperty(field, out var value)
        && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 };
}
