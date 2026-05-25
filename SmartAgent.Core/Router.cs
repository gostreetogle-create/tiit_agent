using System.Text.RegularExpressions;

namespace SmartAgent.Core;

public enum TaskType
{
    SimpleChat,
    CodeGeneration,
    CodeDebug,
    ComplexReasoning,
    Creative,
    DocumentAnalysis,
    WebSearch,
    Math,
    Translation
}

public record RoutingDecision(
    TaskType TaskType,
    string Provider,
    string Model,
    float Temperature,
    int MaxTokens,
    string Reason,
    string Fallback,
    decimal EstimatedCost
);

public record SystemContext(
    bool HasGpu,
    float GpuVramGb,
    float AvailableRamGb,
    bool HasOpenAiKey,
    bool HasAnthropicKey,
    bool HasOpenRouterKey = false
);

public class SmartRouter
{
    private static readonly string[] _priorityOrder =
    {
        "code_gen", "code_debug", "complex", "math",
        "creative", "translate", "search", "docs"
    };

    private static readonly Dictionary<string, Regex> _patterns = new()
    {
        ["code_gen"]   = new(@"(?i)(напиши|создай|сделай).*(код|функци|класс|скрипт)",
                             RegexOptions.Compiled),
        ["code_debug"] = new(@"(?i)(ошибка|баг|не работает|исправь|debug|fix|error)",
                             RegexOptions.Compiled),
        ["complex"]    = new(@"(?i)(проанализируй|сравни|объясни подробно|архитектур)",
                             RegexOptions.Compiled),
        ["math"]       = new(@"(?i)(вычисли|реши|уравнение|интеграл|матрица)",
                             RegexOptions.Compiled),
        ["creative"]   = new(@"(?i)(напиши (рассказ|историю|стихи)|придумай)",
                             RegexOptions.Compiled),
        ["search"]     = new(@"(?i)(найди|поищи|что сейчас|новости|погода)",
                             RegexOptions.Compiled),
        ["translate"]  = new(@"(?i)(переведи|translate|перевод)",
                             RegexOptions.Compiled),
        ["docs"]       = new(@"(?i)(прочитай|анализируй|суммаризируй).*(файл|документ)",
                             RegexOptions.Compiled),
    };

    private readonly Dictionary<string, RoutingDecision> _cache = new();

    public RoutingDecision Route(string query, SystemContext ctx)
    {
        if (_cache.TryGetValue(query, out var cached))
            return cached;

        var taskType = DetectTask(query);
        var decision = BuildDecision(taskType, ctx, query);

        _cache[query] = decision;
        return decision;
    }

    private TaskType DetectTask(string query)
    {
        foreach (var key in _priorityOrder)
        {
            if (_patterns[key].IsMatch(query))
            {
                return key switch
                {
                    "code_gen"   => TaskType.CodeGeneration,
                    "code_debug" => TaskType.CodeDebug,
                    "complex"    => TaskType.ComplexReasoning,
                    "math"       => TaskType.Math,
                    "creative"   => TaskType.Creative,
                    "search"     => TaskType.WebSearch,
                    "translate"  => TaskType.Translation,
                    "docs"       => TaskType.DocumentAnalysis,
                    _            => TaskType.SimpleChat
                };
            }
        }

        return TaskType.SimpleChat;
    }

    private static bool HasAnyCloudKey(SystemContext ctx) =>
        ctx.HasOpenAiKey || ctx.HasAnthropicKey || ctx.HasOpenRouterKey;

    private static string BestCloudProvider(SystemContext ctx)
    {
        if (ctx.HasOpenAiKey) return "openai";
        if (ctx.HasAnthropicKey) return "anthropic";
        if (ctx.HasOpenRouterKey) return "openrouter";
        return "ollama";
    }

    private RoutingDecision BuildDecision(
        TaskType task,
        SystemContext ctx,
        string query)
    {
        return task switch
        {
            TaskType.SimpleChat => new(
                task, "ollama",
                ctx.GpuVramGb >= 8 ? "llama3.2:8b" : "llama3.2:3b",
                0.7f, 2048,
                "Простой чат — локально, бесплатно",
                "ollama", 0m
            ),

            TaskType.CodeGeneration => new(
                task, "ollama",
                ctx.GpuVramGb switch
                {
                    >= 24 => "codellama:34b",
                    >= 16 => "codellama:13b",
                    >= 8  => "codellama:7b",
                    _     => "codellama:7b-q4_0"
                },
                0.2f, 4096,
                "Код — CodeLlama специализирована",
                BestCloudProvider(ctx),
                0m
            ),

            TaskType.CodeDebug => new(
                task, "ollama",
                ctx.GpuVramGb >= 8 ? "codellama:7b" : "codellama:7b-q4_0",
                0.1f, 4096,
                "Отладка — CodeLlama для поиска ошибок",
                BestCloudProvider(ctx),
                0m
            ),

            TaskType.ComplexReasoning when ctx.HasOpenAiKey => new(
                task, "openai", "gpt-4o",
                0.5f, 8192,
                "Сложный анализ — GPT-4o лучший",
                "anthropic", 0.03m
            ),

            TaskType.ComplexReasoning when ctx.HasOpenRouterKey => new(
                task, "openrouter", "gpt-4o",
                0.5f, 8192,
                "Сложный анализ — GPT-4o через OpenRouter",
                "ollama", 0.005m
            ),

            TaskType.ComplexReasoning => new(
                task, "ollama",
                ctx.GpuVramGb >= 16 ? "qwen2.5:14b" : "qwen2.5:7b",
                0.5f, 4096,
                "Анализ локально — нет API ключа",
                "ollama", 0m
            ),

            TaskType.Creative when ctx.HasAnthropicKey => new(
                task, "anthropic", "claude-3-5-sonnet-20241022",
                0.9f, 8192,
                "Творчество — Claude самый лучший",
                "ollama", 0.015m
            ),

            TaskType.Creative when ctx.HasOpenRouterKey => new(
                task, "openrouter", "claude-3.5-sonnet",
                0.9f, 8192,
                "Творчество — Claude через OpenRouter",
                "ollama", 0.003m
            ),

            TaskType.Math => new(
                task, "ollama", "qwen2-math:7b",
                0.1f, 4096,
                "Математика — Qwen2-Math специализирован",
                "openai", 0m
            ),

            TaskType.Translation => new(
                task, "ollama", "qwen2.5:7b",
                0.3f, 2048,
                "Перевод — Qwen2.5 отличен для языков",
                "ollama", 0m
            ),

            _ => new(
                task, "ollama", "llama3.2",
                0.7f, 2048,
                "По умолчанию",
                "ollama", 0m
            )
        };
    }
}
