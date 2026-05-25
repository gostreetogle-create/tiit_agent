using OllamaSharp;
using OllamaSharp.Models;
using OllamaSharp.Models.Chat;
using SmartAgent.Core;
using System.Runtime.CompilerServices;
using CoreMessage = SmartAgent.Core.Message;
using OllamaMessage = OllamaSharp.Models.Chat.Message;

namespace SmartAgent.Providers;

public class OllamaProvider : ILlmProvider
{
    private readonly IOllamaApiClient _client;

    public OllamaProvider(string host = "http://localhost:11434")
    {
        _client = new OllamaApiClient(new Uri(host));
    }

    public async IAsyncEnumerable<string> StreamAsync(
        string model,
        List<CoreMessage> messages,
        float temperature,
        int maxTokens,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        _client.SelectedModel = model;

        var chatMessages = messages.Select(m => new OllamaMessage
        {
            Role = m.Role == "user" ? ChatRole.User : ChatRole.Assistant,
            Content = m.Content
        }).ToList();

        var request = new ChatRequest
        {
            Messages = chatMessages,
            Options = new RequestOptions
            {
                Temperature = temperature,
                NumPredict = maxTokens
            }
        };

        await foreach (var chunk in _client.Chat(request, ct))
        {
            if (chunk?.Message?.Content is { Length: > 0 } content)
                yield return content;
        }
    }

    public async Task<bool> IsModelAvailable(string model)
    {
        var models = await _client.ListLocalModels(default);
        return models.Any(m => m.Name.StartsWith(model, StringComparison.OrdinalIgnoreCase));
    }

    public async IAsyncEnumerable<string> PullModelAsync(string model)
    {
        await foreach (var status in _client.PullModel(model))
        {
            if (status?.Status is { Length: > 0 } s)
                yield return s;
        }
    }
}