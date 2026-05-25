using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace SmartAgent.Core;

public class AgentResponse
{
    public string Provider { get; set; } = "";
    public string Model { get; set; } = "";
    public string Reason { get; set; } = "";
    public decimal Cost { get; set; }
    public IAsyncEnumerable<string>? Stream { get; set; }
}

public class AgentConfig
{
    public string OpenAiKey { get; set; } = "";
    public string AnthropicKey { get; set; } = "";
    public string OpenRouterKey { get; set; } = "";
    public bool PreferLocal { get; set; } = true;
}

public class SmartAgent
{
    private readonly SmartRouter _router;
    private readonly ConcurrentDictionary<string, ILlmProvider> _providers;
    private readonly ConversationMemory _memory = new();
    private readonly SystemContext _ctx;

    public decimal TotalCost { get; private set; }
    public SystemContext SystemContext => _ctx;
    public string MemoryPath { get; set; } = "";

    public SmartAgent(SystemContext ctx, Dictionary<string, ILlmProvider> providers)
    {
        _router = new SmartRouter();
        _ctx = ctx;
        _providers = new ConcurrentDictionary<string, ILlmProvider>(providers);
    }

    public AgentResponse Chat(string userMessage, CancellationToken ct = default)
    {
        var decision = _router.Route(userMessage, _ctx);

        _memory.Add(new Message("user", userMessage));

        ILlmProvider? provider = null;
        if (!_providers.TryGetValue(decision.Provider, out provider))
        {
            if (!_providers.TryGetValue(decision.Fallback, out provider))
            {
                _providers.TryGetValue("ollama", out provider);
            }
        }

        TotalCost += decision.EstimatedCost;

        return new AgentResponse
        {
            Provider = decision.Provider,
            Model = decision.Model,
            Reason = decision.Reason,
            Cost = decision.EstimatedCost,
            Stream = provider != null
                ? StreamResponse(provider, decision.Model, decision.Temperature, decision.MaxTokens, ct)
                : null
        };
    }

    private async IAsyncEnumerable<string> StreamResponse(
        ILlmProvider provider,
        string model,
        float temperature,
        int maxTokens,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var fullResponse = new System.Text.StringBuilder();
        var messages = GetContextMessages();

        try
        {
            await foreach (var chunk in provider.StreamAsync(
                model, messages, temperature, maxTokens, ct))
            {
                fullResponse.Append(chunk);
                yield return chunk;
            }
        }
        finally
        {
            if (fullResponse.Length > 0)
                _memory.Add(new Message("assistant", fullResponse.ToString()));
            if (!string.IsNullOrEmpty(MemoryPath))
                _memory.SaveToFile(MemoryPath);
        }
    }

    private List<Message> GetContextMessages()
    {
        var result = new List<Message>
        {
            new("system",
                "Ты умный ассистент. Отвечай на языке пользователя.")
        };
        result.AddRange(_memory.GetRecent(20));
        return result;
    }

    public static SystemContext DetectSystemContext(AgentConfig config)
    {
        bool hasGpu = false;
        float vram = 0f;

        try
        {
            var process = System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "nvidia-smi",
                    Arguments = "--query-gpu=memory.total --format=csv,noheader",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            );
            if (process != null)
            {
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                if (float.TryParse(
                    output.Replace("MiB", "").Trim(),
                    out float mb))
                {
                    hasGpu = true;
                    vram = mb / 1024f;
                }
            }
        }
        catch { }

        var ram = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1e9f;

        return new SystemContext(
            HasGpu: hasGpu,
            GpuVramGb: vram,
            AvailableRamGb: (float)ram,
            HasOpenAiKey: !string.IsNullOrEmpty(config.OpenAiKey),
            HasAnthropicKey: !string.IsNullOrEmpty(config.AnthropicKey),
            HasOpenRouterKey: !string.IsNullOrEmpty(config.OpenRouterKey)
        );
    }

    public void ClearMemory() => _memory.Clear();
    public int MessageCount => _memory.Count;
}
