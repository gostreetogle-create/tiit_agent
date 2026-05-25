using CommunityToolkit.Mvvm.ComponentModel;
using SmartAgent.Core;
using SmartAgent.Providers;
using System.Collections.ObjectModel;
using AgentCore = SmartAgent.Core.SmartAgent;

namespace SmartAgent.UI.ViewModels;

public class ChatMessageViewModel : ObservableObject
{
    private string _role = "";
    private string _content = "";

    public string Role
    {
        get => _role;
        set => SetProperty(ref _role, value);
    }

    public string Content
    {
        get => _content;
        set => SetProperty(ref _content, value);
    }

    public bool IsUser => Role == "user";
    public bool IsAssistant => Role == "assistant";
}

public class ChatHistoryItem : ObservableObject
{
    private string _title = "";
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }
}

public class MainViewModel : ObservableObject
{
    private AgentCore _agent;
    private CancellationTokenSource? _cts;
    private decimal _totalCost;
    private string _infoProvider = "";
    private string _infoModel = "";
    private string _infoReason = "";
    private string _infoGpu = "";
    private string _infoRam = "";
    private bool _isLoading;

    public ObservableCollection<ChatMessageViewModel> Messages { get; } = new();
    public ObservableCollection<ChatHistoryItem> ChatHistory { get; } = new();

    public decimal TotalCost
    {
        get => _totalCost;
        set => SetProperty(ref _totalCost, value);
    }

    public string InfoProvider
    {
        get => _infoProvider;
        set => SetProperty(ref _infoProvider, value);
    }

    public string InfoModel
    {
        get => _infoModel;
        set => SetProperty(ref _infoModel, value);
    }

    public string InfoReason
    {
        get => _infoReason;
        set => SetProperty(ref _infoReason, value);
    }

    public string InfoGpu
    {
        get => _infoGpu;
        set => SetProperty(ref _infoGpu, value);
    }

    public string InfoRam
    {
        get => _infoRam;
        set => SetProperty(ref _infoRam, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public int MessageCount => Messages.Count;

    public MainViewModel()
    {
        _agent = CreateAgent(LoadConfig());
        ChatHistory.Add(new ChatHistoryItem { Title = "Новый чат" });
        LoadSystemInfo();
    }

    private static AgentCore CreateAgent(AgentConfig config)
    {
        var ctx = AgentCore.DetectSystemContext(config);
        var providers = BuildProviders(config);
        var agent = new AgentCore(ctx, providers);
        agent.MemoryPath = GetMemoryPath();
        return agent;
    }

    private void LoadSystemInfo()
    {
        var ctx = _agent.SystemContext;
        InfoGpu = ctx.HasGpu ? $"GPU: {ctx.GpuVramGb:F1} ГБ VRAM" : "GPU: не обнаружен";
        InfoRam = $"RAM: {ctx.AvailableRamGb:F1} ГБ доступно";
    }

    public void ReloadConfig()
    {
        var config = LoadConfig();
        _agent = CreateAgent(config);
        InfoProvider = "";
        InfoModel = "";
        InfoReason = "";
        LoadSystemInfo();
    }

    private static Dictionary<string, ILlmProvider> BuildProviders(AgentConfig config)
    {
        var providers = new Dictionary<string, ILlmProvider>
        {
            ["ollama"] = new OllamaProvider(),
        };

        if (!string.IsNullOrEmpty(config.OpenAiKey))
            providers["openai"] = new OpenAiProvider(config.OpenAiKey);

        if (!string.IsNullOrEmpty(config.AnthropicKey))
            providers["anthropic"] = new AnthropicProvider(config.AnthropicKey);

        if (!string.IsNullOrEmpty(config.OpenRouterKey))
            providers["openrouter"] = new OpenRouterProvider(config.OpenRouterKey);

        return providers;
    }

    public AgentResponse Chat(string message)
    {
        Cancel();
        _cts = new CancellationTokenSource();
        return _agent.Chat(message, _cts.Token);
    }

    public void Cancel()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }
    }

    public void UpdateRoutingInfo(AgentResponse response)
    {
        InfoProvider = response.Provider;
        InfoModel = response.Model;
        InfoReason = response.Reason;
    }

    public void AddUserMessage(string content)
    {
        Messages.Add(new ChatMessageViewModel
        {
            Role = "user",
            Content = content
        });
        OnPropertyChanged(nameof(MessageCount));
    }

    public void AddAssistantMessage(string content)
    {
        Messages.Add(new ChatMessageViewModel
        {
            Role = "assistant",
            Content = content
        });
        OnPropertyChanged(nameof(MessageCount));
    }

    public void UpdateLastAssistantMessage(string content)
    {
        var last = Messages.LastOrDefault(m => m.Role == "assistant");
        if (last != null)
            last.Content = content;
    }

    public void NewChat()
    {
        Messages.Clear();
        _agent.ClearMemory();
        TotalCost = 0;
        InfoProvider = "";
        InfoModel = "";
        InfoReason = "";
        ChatHistory.Add(new ChatHistoryItem { Title = "Новый чат" });
        OnPropertyChanged(nameof(MessageCount));
    }

    public string GetGpuStatus()
    {
        try
        {
            var process = System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "nvidia-smi",
                    Arguments = "--query-gpu=name,memory.total --format=csv,noheader",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            );
            if (process != null)
            {
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                return $"GPU: {output.Trim()}";
            }
        }
        catch { }
        return "GPU: не обнаружен";
    }

    private static AgentConfig LoadConfig()
    {
        var configPath = GetConfigPath();

        if (!System.IO.File.Exists(configPath))
            return new AgentConfig();

        try
        {
            var json = System.IO.File.ReadAllText(configPath);
            return System.Text.Json.JsonSerializer.Deserialize<AgentConfig>(json)
                   ?? new AgentConfig();
        }
        catch
        {
            return new AgentConfig();
        }
    }

    private static string GetConfigPath()
    {
        return System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SmartAgent", "config.json"
        );
    }

    private static string GetMemoryPath()
    {
        return System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SmartAgent", "memory.json"
        );
    }
}
