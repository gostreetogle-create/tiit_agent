namespace SmartAgent.Core;

public interface ILlmProvider
{
    IAsyncEnumerable<string> StreamAsync(
        string model,
        List<Message> messages,
        float temperature,
        int maxTokens,
        CancellationToken ct = default
    );
}
