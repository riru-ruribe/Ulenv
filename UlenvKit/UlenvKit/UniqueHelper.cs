using System.Runtime.CompilerServices;

namespace Ulenv;

public readonly struct UniqueHelper<T>(ulong loop)
{
    static readonly ulong count = typeof(T).ToSerialHash();
    readonly ulong loop = loop;
    public readonly Unique Unique => new(count, loop);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Unique(UniqueHelper<T> x) => new(count, x.loop);
}
