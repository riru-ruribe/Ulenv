namespace Ulenv;

public interface ICancelUnique : IDisposable
{
    bool IsCancellationRequested { get; }
    VersionToken VersionToken { get; }
    Unique Unique { get; }
}
