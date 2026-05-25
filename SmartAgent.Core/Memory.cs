using System.Collections.Concurrent;

namespace SmartAgent.Core;

public record Message(string Role, string Content);

public class ConversationMemory
{
    private readonly ConcurrentBag<Message> _messages = new();
    private readonly int _maxMessages;

    public ConversationMemory(int maxMessages = 100)
    {
        _maxMessages = maxMessages;
    }

    public void Add(Message message)
    {
        _messages.Add(message);
        TrimIfNeeded();
    }

    public void Add(string role, string content)
    {
        Add(new Message(role, content));
    }

    public IReadOnlyList<Message> GetRecent(int count = 20)
    {
        return _messages.TakeLast(count).ToList();
    }

    public IReadOnlyList<Message> GetAll()
    {
        return _messages.ToList();
    }

    public void Clear()
    {
        while (_messages.TryTake(out _)) { }
    }

    public int Count => _messages.Count;

    public string GetContextWindow(int maxChars = 8000)
    {
        var recent = _messages.TakeLast(20);
        var result = new System.Text.StringBuilder();
        foreach (var msg in recent)
        {
            if (result.Length + msg.Content.Length > maxChars)
                break;
            result.AppendLine($"[{msg.Role}]: {msg.Content}");
        }
        return result.ToString();
    }

    private void TrimIfNeeded()
    {
        while (_messages.Count > _maxMessages)
        {
            _messages.TryTake(out _);
        }
    }

    public void SaveToFile(string path)
    {
        var list = _messages.ToList();
        var json = System.Text.Json.JsonSerializer.Serialize(list, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        var dir = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllText(path, json);
    }

    public static ConversationMemory LoadFromFile(string path, int maxMessages = 100)
    {
        var memory = new ConversationMemory(maxMessages);
        if (!System.IO.File.Exists(path))
            return memory;
        try
        {
            var json = System.IO.File.ReadAllText(path);
            var list = System.Text.Json.JsonSerializer.Deserialize<List<Message>>(json);
            if (list != null)
                foreach (var msg in list)
                    memory.Add(msg);
        }
        catch { }
        return memory;
    }
}
