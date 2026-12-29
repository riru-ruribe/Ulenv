namespace Ulenv;

[Serializable]
public struct UniqueKeyResult(SerialUnique unique, int index)
{
    public SerialUnique unique = unique;
    public int index = index;
}
