namespace Ulenv;

[Serializable]
public struct UniqueKeyResult(SerialUnique unique, int index) : IEquatable<UniqueKeyResult>
{
    public SerialUnique unique = unique;
    public int index = index;
    public readonly bool Equals(UniqueKeyResult other) => index == other.index && unique == other.unique;
    public override readonly bool Equals(object? obj) => obj is UniqueKeyResult ukr && Equals(ukr);
    public override readonly int GetHashCode() => HashCode.Combine(unique.GetHashCode(), index);
    public static bool operator ==(UniqueKeyResult a, UniqueKeyResult b) => a.index == b.index && a.unique == b.unique;
    public static bool operator !=(UniqueKeyResult a, UniqueKeyResult b) => a.index != b.index || a.unique != b.unique;
}
