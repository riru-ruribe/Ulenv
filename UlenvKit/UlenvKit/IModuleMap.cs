using System.Diagnostics.CodeAnalysis;

namespace Ulenv;

public interface IModuleMap
{
    object this[Unique key] { get; set; }
    IEnumerable<Unique> Keys { get; }
    IEnumerable<object> Values { get; }
    T Get<T>(Unique key);
    bool ContainsKey(Unique key);
    bool Remove(Unique key);
    bool Remove(Unique key, [MaybeNullWhen(false)] out object value);
    bool TryGetValue<T>(Unique key, [MaybeNullWhen(false)] out T value);
    void Awake();
    void Notify();
}
