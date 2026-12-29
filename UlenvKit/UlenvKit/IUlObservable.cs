namespace Ulenv;

public interface IUlObservable
{
    void Subscribe<T>(IResolvable observer) where T : unmanaged, IUlCallback<Unique>;
}
