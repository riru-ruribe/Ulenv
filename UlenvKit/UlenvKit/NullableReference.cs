namespace Ulenv;

public readonly struct NullableReference(object target)
{
    public readonly bool Is = true;
    public readonly object Target = target;
}
