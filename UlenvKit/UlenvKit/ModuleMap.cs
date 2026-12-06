using System.Collections.Generic;

namespace Ulenv;

public sealed class ModuleMap : Dictionary<Unique, object>, IModuleMap
{
    readonly HashSet<IAwakable> awakables = new();
    readonly List<INotifiable> notifiables = new();
    static readonly List<IAwakable> lazy = new();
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
    public bool TryGetValue<T>(Unique key, out T value)
    {
        if (TryGetValue(key, out var obj))
        {
            value = (T)obj;
            return true;
        }
        value = default;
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
    public ModuleMap() : base(new UniqueComparer()) { }
}
