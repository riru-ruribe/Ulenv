using System.Runtime.CompilerServices;

namespace Ulenv;

public unsafe readonly struct UlCallback(object methodContainer, delegate*<object, object, int, void> dlg, CancellationToken ct)
{
    readonly object methodContainer = methodContainer;
    readonly delegate*<object, object, int, void> dlg = dlg;
    readonly CancellationToken ct = ct;
    public bool IsValid
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => methodContainer != null;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Invoke(object args, int code)
    {
        if (ct.IsCancellationRequested || methodContainer == null) return;
        dlg(methodContainer, args, code);
    }
}
