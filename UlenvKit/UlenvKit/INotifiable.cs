namespace Ulenv;

public interface INotifiable
{
    bool Once { get; }
    void Notify(IModuleMap moduleMap);
}
