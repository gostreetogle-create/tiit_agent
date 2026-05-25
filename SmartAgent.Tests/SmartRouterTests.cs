using SmartAgent.Core;
using Xunit;

namespace SmartAgent.Tests;

public class SmartRouterTests
{
    private readonly SmartRouter _router = new();
    private readonly SystemContext _defaultCtx = new(
        HasGpu: true,
        GpuVramGb: 8,
        AvailableRamGb: 16,
        HasOpenAiKey: true,
        HasAnthropicKey: true
    );

    [Fact]
    public void SimpleChat_RoutesToOllama()
    {
        var decision = _router.Route("Привет!", _defaultCtx);
        Assert.Equal("ollama", decision.Provider);
        Assert.Equal(TaskType.SimpleChat, decision.TaskType);
        Assert.Equal(0m, decision.EstimatedCost);
    }

    [Fact]
    public void CodeGeneration_RoutesToOllamaCodeLlama()
    {
        var decision = _router.Route("Напиши код функции сортировки", _defaultCtx);
        Assert.Equal("ollama", decision.Provider);
        Assert.Equal(TaskType.CodeGeneration, decision.TaskType);
        Assert.Contains("codellama", decision.Model);
    }

    [Fact]
    public void CodeDebug_RoutesToCodeLlama()
    {
        var decision = _router.Route("Исправь ошибку в коде", _defaultCtx);
        Assert.Equal(TaskType.CodeDebug, decision.TaskType);
        Assert.Contains("codellama", decision.Model);
    }

    [Fact]
    public void ComplexReasoning_WithOpenAi_RoutesToGpt4()
    {
        var decision = _router.Route("Проанализируй архитектуру системы", _defaultCtx);
        Assert.Equal("openai", decision.Provider);
        Assert.Equal(TaskType.ComplexReasoning, decision.TaskType);
    }

    [Fact]
    public void ComplexReasoning_WithoutOpenAi_RoutesToLocal()
    {
        var ctx = _defaultCtx with { HasOpenAiKey = false };
        var decision = _router.Route("Проанализируй архитектуру системы", ctx);
        Assert.Equal("ollama", decision.Provider);
    }

    [Fact]
    public void Creative_WithAnthropic_RoutesToClaude()
    {
        var decision = _router.Route("Напиши рассказ о космосе", _defaultCtx);
        Assert.Equal("anthropic", decision.Provider);
        Assert.Equal(TaskType.Creative, decision.TaskType);
    }

    [Fact]
    public void Creative_WithoutAnthropic_RoutesToLocal()
    {
        var ctx = _defaultCtx with { HasAnthropicKey = false };
        var decision = _router.Route("Напиши рассказ о космосе", ctx);
        Assert.Equal("ollama", decision.Provider);
    }

    [Fact]
    public void Math_RoutesToQwenMath()
    {
        var decision = _router.Route("Вычисли интеграл", _defaultCtx);
        Assert.Equal(TaskType.Math, decision.TaskType);
        Assert.Contains("math", decision.Model);
    }

    [Fact]
    public void Translation_RoutesToQwen()
    {
        var decision = _router.Route("Переведи текст на английский", _defaultCtx);
        Assert.Equal(TaskType.Translation, decision.TaskType);
    }

    [Fact]
    public void Caching_ReturnsSameDecision()
    {
        var query = "Напиши код";
        var first = _router.Route(query, _defaultCtx);
        var second = _router.Route(query, _defaultCtx);
        Assert.Equal(first.Model, second.Model);
        Assert.Equal(first.Provider, second.Provider);
    }

    [Fact]
    public void GpuVram_AffectsModelSelection()
    {
        var lowVram = _defaultCtx with { GpuVramGb = 4 };
        var decision = _router.Route("Напиши код функции", lowVram);
        Assert.Contains("q4_0", decision.Model);
    }

    [Fact]
    public void DetectTask_PriorityOrder_CodeOverTranslate()
    {
        var decision = _router.Route("Напиши код и переведи комментарии", _defaultCtx);
        Assert.Equal(TaskType.CodeGeneration, decision.TaskType);
    }
}
