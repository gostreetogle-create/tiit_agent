using SmartAgent.Core;

namespace SmartAgent.Providers;

public class AnthropicProvider : ILlmProvider
{
    private readonly string _apiKey;

    public AnthropicProvider(string apiKey)
    {
        _apiKey = apiKey;
    }

    public async IAsyncEnumerable<string> StreamAsync(
        string model,
        List<Message> messages,
        float temperature,
        int maxTokens,
        CancellationToken ct = default)
    {
        var client = new Anthropic.SDK.Anthropic(new Anthropic.SDK.APIAuthentication(_apiKey));

        var anthropicMessages = messages
            .Where(m => m.Role != "system")
            .Select(m => new Anthropic.SDK.Message
            {
                Role = m.Role == "user"
                    ? Anthropic.SDK.RoleType.User
                    : Anthropic.SDK.RoleType.Assistant,
                Content = m.Content
            }).ToList();

        var systemMsg = messages
            .FirstOrDefault(m => m.Role == "system")?.Content
            ?? "Ты умный ассистент.";

        var request = new Anthropic.SDK.MessageParameters
        {
            Model = model,
            Messages = anthropicMessages,
            System = systemMsg,
            MaxTokens = maxTokens,
            Temperature = temperature,
            Stream = true
        };

        await foreach (var res in client.Messages.StreamMessageAsync(request, ct))
        {
            if (res.Delta?.Text is { Length: > 0 } text)
                yield return text;
            else if (res.ContentBlock?.Text is { Length: > 0 } blockText)
                yield return blockText;
        }
    }
}
