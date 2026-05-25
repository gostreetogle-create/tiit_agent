using Anthropic.SDK;
using Anthropic.SDK.Messaging;
using SmartAgent.Core;
using System.Runtime.CompilerServices;
using CoreMessage = SmartAgent.Core.Message;

namespace SmartAgent.Providers;

public class AnthropicProvider : ILlmProvider
{
    private readonly AnthropicClient _client;

    public AnthropicProvider(string apiKey)
    {
        _client = new AnthropicClient(new APIAuthentication(apiKey));
    }

    public async IAsyncEnumerable<string> StreamAsync(
        string model,
        List<CoreMessage> messages,
        float temperature,
        int maxTokens,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var anthropicMessages = messages
            .Where(m => m.Role != "system")
            .Select(m => new Anthropic.SDK.Messaging.Message(
                m.Role == "user" ? RoleType.User : RoleType.Assistant,
                m.Content
            )).ToList();

        var systemMsg = messages
            .FirstOrDefault(m => m.Role == "system")?.Content;

        var request = new MessageParameters
        {
            Model = model,
            Messages = anthropicMessages,
            MaxTokens = maxTokens,
            Temperature = (decimal)temperature,
            Stream = true
        };

        if (!string.IsNullOrEmpty(systemMsg))
        {
            request.System = new List<SystemMessage>
            {
                new SystemMessage(systemMsg)
            };
        }

        await foreach (var res in _client.Messages.StreamClaudeMessageAsync(request, ct))
        {
            if (res.Delta?.Text is { Length: > 0 } text)
                yield return text;
        }
    }
}