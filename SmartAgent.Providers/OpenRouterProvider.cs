using SmartAgent.Core;
using System.ClientModel;
using System.Runtime.CompilerServices;

namespace SmartAgent.Providers;

public class OpenRouterProvider : ILlmProvider
{
    private readonly ApiKeyCredential _credential;
    private static readonly Uri Endpoint = new("https://openrouter.ai/api/v1");

    public OpenRouterProvider(string apiKey)
    {
        _credential = new ApiKeyCredential(apiKey);
    }

    public async IAsyncEnumerable<string> StreamAsync(
        string model,
        List<Message> messages,
        float temperature,
        int maxTokens,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var options = new OpenAI.OpenAIClientOptions
        {
            Endpoint = Endpoint
        };

        var client = new OpenAI.Chat.ChatClient(model, _credential, options);

        var chatMessages = messages.Select<Message,
            OpenAI.Chat.ChatMessage>(m => m.Role switch
        {
            "system" => OpenAI.Chat.ChatMessage.CreateSystemMessage(m.Content),
            "assistant" => OpenAI.Chat.ChatMessage.CreateAssistantMessage(m.Content),
            _ => OpenAI.Chat.ChatMessage.CreateUserMessage(m.Content)
        }).ToList();

        var completionOptions = new OpenAI.Chat.ChatCompletionOptions
        {
            Temperature = temperature,
            MaxOutputTokenCount = maxTokens,
        };

        await foreach (var update in client
            .CompleteChatStreamingAsync(chatMessages, completionOptions, ct))
        {
            foreach (var part in update.ContentUpdate)
                yield return part.Text;
        }
    }
}