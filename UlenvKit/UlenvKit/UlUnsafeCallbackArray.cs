using System.Runtime.InteropServices;

namespace Ulenv;

public unsafe struct UlUnsafeCallbackArray(int capacity) : IDisposable
{
    UlUnsafeCallback* ptr = (UlUnsafeCallback*)Marshal.AllocHGlobal(UlUnsafeCallback.Size * capacity);
    readonly int capacity = capacity;
    int length = 0;
    public readonly int Length => length;
    public readonly bool IsValid => ptr != null;
    public readonly void Invoke(object args)
    {
        for (var i = 0; i < length; i++) ptr[i].Invoke(args, i);
    }
    public void Add(UlUnsafeCallback value)
    {
        if (length >= capacity) return;
        ptr[length++] = value;
    }
    public void Fill()
    {
        for (var i = 0; i < capacity; i++) ptr[i] = default;
    }
    public void Clear()
    {
        for (var i = 0; i < length; i++) ptr[i].Dispose();
        length = 0;
    }
    public void Dispose()
    {
        if (ptr == null) return;
        for (int i = 0; i < length; i++) ptr[i].Dispose();
        Marshal.FreeHGlobal((IntPtr)ptr);
        ptr = null;
        length = 0;
    }
}
