using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Threading;

namespace Ulenv;

public class Result<T>(T value, IEqualityComparer<T> comparer) : IResult<T>
{
    readonly IEqualityComparer<T> comparer = comparer;
    T value = value;
    bool fake;

    public T Value => value;
    public bool Yet => comparer.Equals(value, default);

    public async UniTask<T> Wait()
    {
        while (Yet) await UniTask.Yield();
        while (fake) await UniTask.Yield();
        return value;
    }

    public async UniTask<T> Wait(CancellationToken ct)
    {
        while (Yet)
        {
            if (ct.IsCancellationRequested) return default;
            await UniTask.Yield();
        }
        while (fake)
        {
            if (ct.IsCancellationRequested) return default;
            await UniTask.Yield();
        }
        return value;
    }

    public void Real(T value) => this.value = value;

    public void Fake(T value)
    {
        this.value = value;
        fake = true;
    }

    public void Approve() => fake = false;

    public Result() : this(default, EqualityComparer<T>.Default) { }
    public Result(IEqualityComparer<T> comparer) : this(default, comparer) { }
    public Result(T value) : this(value, EqualityComparer<T>.Default) { }
}
