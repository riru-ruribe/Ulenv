using System.Runtime.CompilerServices;

namespace Ulenv;

public unsafe readonly struct UlUnsafeCallback<T>(T identifier, delegate*<T, object, int, void> dlg) where T : unmanaged
{
    internal static readonly int Size = Unsafe.SizeOf<UlUnsafeCallback<T>>();
    readonly T identifier = identifier;
    readonly IntPtr dlg = new(dlg);
    public void Invoke(object args, int i) => ((delegate*<T, object, int, void>)dlg)(identifier, args, i);
}
