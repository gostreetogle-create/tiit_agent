using SmartAgent.Core;
using System.Runtime.CompilerServices;

namespace SmartAgent.Providers;

public class OpenAiProvider : ILlmProvider
{
    private readonly string _apiKey;
    private readonly Dictionary<string, OpenAI.Chat.ChatClient> _clientCache = new();

    public OpenAiProvider(string apiKey)
    {
        _apiKey = apiKey;
    }

    private OpenAI.Chat.ChatClient GetClient(string model)
    {
        if (!_clientCache.TryGetValue(model, out var client))
        {
            client = new OpenAI.Chat.ChatClient(model, new System.ClientModel.ApiKeyCredential(_apiKey));
            _clientCache[model] = client;
        }
        return client;
    }

    public async IAsyncEnumerable<string> StreamAsync(
        string model,
        List<Message> messages,
        float temperature,
        int maxTokens,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var client = GetClient(model);

        var chatMessages = messages.Select<Message,
            OpenAI.Chat.ChatMessage>(m => m.Role switch
        {
            "system" => OpenAI.Chat.ChatMessage.CreateSystemMessage(m.Content),
            "assistant" => OpenAI.Chat.ChatMessage.CreateAssistantMessage(m.Content),
            _ => OpenAI.Chat.ChatMessage.CreateUserMessage(m.Content)
        }).ToList();

        var options = new OpenAI.Chat.ChatCompletionOptions
        {
            Temperature = temperature,
            MaxOutputTokenCount = maxTokens,
        };

        await foreach (var update in client
            .CompleteChatStreamingAsync(chatMessages, options, ct))
        {
            foreach (var part in update.ContentUpdate)
                yield return part.Text;
        }
    }
}
