using OllamaSharp;
using SmartAgent.Core;

namespace SmartAgent.Providers;

public class OllamaProvider : ILlmProvider
{
    private readonly OllamaApiClient _client;

    public OllamaProvider(string host = "http://localhost:11434")
    {
        _client = new OllamaApiClient(new Uri(host));
    }

    public async IAsyncEnumerable<string> StreamAsync(
        string model,
        List<Message> messages,
        float temperature,
        int maxTokens,
        CancellationToken ct = default)
    {
        _client.SelectedModel = model;

        var chatMessages = messages.Select(m => new Message
        {
            Role = m.Role == "user" ? ChatRoleType.User : ChatRoleType.Assistant,
            Content = m.Content
        }).ToList();

        var chat = new Chat(_client);

        foreach (var msg in chatMessages)
        {
            var response = chat.Send(msg.Content, ct);
            await foreach (var token in response)
            {
                if (!string.IsNullOrEmpty(token))
                    yield return token;
            }
        }
    }

    public async Task<bool> IsModelAvailable(string model)
    {
        var models = await _client.ListLocalModelsAsync();
        return models.Any(m => m.Name.StartsWith(model));
    }

    public async Task PullModelAsync(
        string model,
        IProgress<string>? progress = null)
    {
        await foreach (var status in _client.PullModelAsync(model))
        {
            progress?.Report(status?.Status ?? "");
        }
    }
}