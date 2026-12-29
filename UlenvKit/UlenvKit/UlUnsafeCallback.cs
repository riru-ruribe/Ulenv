#nullable disable
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Ulenv;

public unsafe readonly struct UlUnsafeCallback(object methodContainer, delegate*<object, object, int, void> dlg) : IDisposable
{
    internal static readonly int Size = Unsafe.SizeOf<UlUnsafeCallback>();
    readonly GCHandle handle = GCHandle.Alloc(methodContainer, GCHandleType.Pinned);
    readonly IntPtr dlg = new(dlg);
    public void Invoke(object args, int i) => ((delegate*<object, object, int, void>)dlg)(handle.Target, args, i);
    public void Dispose()
    {
        if (handle.IsAllocated) handle.Free();
    }
}
