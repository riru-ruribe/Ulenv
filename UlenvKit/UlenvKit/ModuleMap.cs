using System.Diagnostics.CodeAnalysis;

namespace Ulenv;

public sealed class ModuleMap : Dictionary<Unique, object>, IModuleMap
{
    readonly HashSet<IAwakable> awakables;
    readonly List<INotifiable> notifiables;
    static readonly List<IAwakable> lazy = [];
    IEnumerable<Unique> IModuleMap.Keys => Keys;
    IEnumerable<object> IModuleMap.Values => Values;
    new public object this[Unique key]
    {
        get => base[key];
        set
        {
            base[key] = value;
            if (value is IAwakable a) awakables.Add(a);
            if (value is INotifiable n) notifiables.Add(n);
        }
    }
    public T Get<T>(Unique key) => (T)base[key];
    public bool TryGetValue<T>(Unique key, [MaybeNullWhen(false)] out T value)
    {
        if (TryGetValue(key, out var obj))
        {
            value = (T)obj;
            return true;
        }
        value = default;
        return false;
    }
    new public bool Remove(Unique key) => Remove(key, out _);
    new public bool Remove(Unique key, [MaybeNullWhen(false)] out object value)
    {
        if (base.Remove(key, out value))
        {
            if (value is IAwakable a) awakables.Remove(a);
            if (value is INotifiable n) notifiables.Remove(n);
            return true;
        }
        return false;
    }
    public void Awake()
    {
        foreach (var a in awakables)
        {
            if (a.Lazy)
            {
                lazy.Add(a);
                continue;
            }
            a.Awaken(this);
        }
        awakables.Clear();
        foreach (var a in lazy) a.Awaken(this);
        lazy.Clear();
    }
    public void Notify()
    {
        var i = 0;
        while (i < notifiables.Count)
        {
            var n = notifiables[i];
            n.Notify(this);
            if (n.Once)
            {
                notifiables.RemoveAt(i);
                continue;
            }
            i++;
        }
    }
    public ModuleMap() : base(new UniqueComparer())
    {
        awakables = [];
        notifiables = [];
    }
    public ModuleMap(int capacity) : base(new UniqueComparer())
    {
        awakables = new(capacity);
        notifiables = new(capacity);
    }
}
