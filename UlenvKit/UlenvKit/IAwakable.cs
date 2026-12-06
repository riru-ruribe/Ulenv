namespace Ulenv;

public interface IAwakable
{
    bool Lazy { get; }
    void Awaken(IModuleMap moduleMap);
}
