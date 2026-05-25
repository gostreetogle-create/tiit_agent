using SmartAgent.Core;
using Xunit;

namespace SmartAgent.Tests;

public class ConversationMemoryTests
{
    [Fact]
    public void Add_IncrementsCount()
    {
        var memory = new ConversationMemory();
        memory.Add("user", "Hello");
        Assert.Equal(1, memory.Count);
    }

    [Fact]
    public void GetRecent_ReturnsLastN()
    {
        var memory = new ConversationMemory();
        for (int i = 0; i < 30; i++)
            memory.Add("user", $"Message {i}");

        var recent = memory.GetRecent(5);
        Assert.Equal(5, recent.Count);
    }

    [Fact]
    public void Clear_RemovesAll()
    {
        var memory = new ConversationMemory();
        memory.Add("user", "Hello");
        memory.Add("assistant", "Hi");
        memory.Clear();
        Assert.Equal(0, memory.Count);
    }

    [Fact]
    public void MaxMessages_TrimsOld()
    {
        var memory = new ConversationMemory(maxMessages: 5);
        for (int i = 0; i < 10; i++)
            memory.Add("user", $"Message {i}");

        Assert.Equal(5, memory.Count);
    }
}
