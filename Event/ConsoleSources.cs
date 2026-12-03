using System.Collections.Concurrent;

namespace Event;

public sealed class ConsoleSources
{
    private readonly ConcurrentDictionary<string, string> _connections = new();
    public string? Find(string source) => _connections.GetValueOrDefault(source);
    public void Connect(string source, string id) => _connections[source] = id;
    public void Disconnect(string source, string id) => _connections.TryRemove(new KeyValuePair<string, string>(source, id));
}
