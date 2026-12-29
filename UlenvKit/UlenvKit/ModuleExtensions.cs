using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Ulenv;

public static class ModuleExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T Get<T>(this IModuleMap self) where T : SResolvable
        => (T)self[T.Unique];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryGet<T>(this IModuleMap self, [MaybeNullWhen(false)] out T value) where T : SResolvable
        => self.TryGetValue(T.Unique, out value);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ModuleScope Resolve(this IModuleMap self, Unique unique, object value)
    {
        self[unique] = value;
        return new(self, unique);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ModuleScope Resolve<T>(this IModuleMap self, T value, UniqueHelper<T> helper) where T : class
    {
        self[helper] = value;
        return new(self, helper);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ModuleScope Resolve(this IModuleMap self, IResolvable value)
    {
        self[value.Unique] = value;
        return new(self, value.Unique);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ModuleScope Resolve<T>(this IModuleMap self, T value) where T : SResolvable
    {
        self[T.Unique] = value;
        return new(self, T.Unique);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ModuleScope ResolveTemp(this IModuleMap self, Unique unique, object value)
    {
        var prev = self[unique];
        self[unique] = value;
        return new(self, unique, new(prev));
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ModuleScope ResolveTemp<T>(this IModuleMap self, T value, UniqueHelper<T> helper) where T : class
    {
        var prev = self[helper];
        self[helper] = value;
        return new(self, helper, new(prev));
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ModuleScope ResolveTemp(this IModuleMap self, IResolvable value)
    {
        var prev = self[value.Unique];
        self[value.Unique] = value;
        return new(self, value.Unique, new(prev));
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ModuleScope ResolveTemp<T>(this IModuleMap self, T value) where T : SResolvable
    {
        var prev = self[T.Unique];
        self[T.Unique] = value;
        return new(self, T.Unique, new(prev));
    }
}
