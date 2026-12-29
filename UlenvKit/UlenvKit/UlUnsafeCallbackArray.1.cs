using System.Runtime.InteropServices;

namespace Ulenv;

public unsafe struct UlUnsafeCallbackArray<T>(int capacity) : IDisposable where T : unmanaged
{
    UlUnsafeCallback<T>* ptr = (UlUnsafeCallback<T>*)Marshal.AllocHGlobal(UlUnsafeCallback<T>.Size * capacity);
    readonly int capacity = capacity;
    int length = 0;
    public readonly int Length => length;
    public readonly bool IsValid => ptr != null;
    public readonly void Invoke(object args)
    {
        for (var i = 0; i < length; i++) ptr[i].Invoke(args, i);
    }
    public void Add(UlUnsafeCallback<T> value)
    {
        if (length >= capacity) return;
        ptr[length++] = value;
    }
    public void Fill()
    {
        for (var i = 0; i < capacity; i++) ptr[i] = default;
    }
    public void Clear() => length = 0;
    public void Dispose()
    {
        if (ptr == null) return;
        Marshal.FreeHGlobal((IntPtr)ptr);
        ptr = null;
        length = 0;
    }
}
