#pragma warning disable IDE1006

namespace Ulenv;

public interface IUlCallbackHolder
{
    CancellationToken destroyCancellationToken { get; }
    UlCallback Callback { set; }
}
