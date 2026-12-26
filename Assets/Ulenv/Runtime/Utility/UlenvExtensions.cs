#pragma warning disable UNT0008
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Ulenv
{
    public static class UlenvExtensions
    {
        const string Ignore = "Canvas (Environment)";

        public static string NameWithParent(this Transform self)
        {
            var ret = self?.name;
            var t = self?.parent;
            while (t != null)
            {
                ret = $"{t.name}/{ret}";
                t = t.parent;
            }
            return ret;
        }

        public static string NameWithRoot(this Transform self)
        {
            var ret = self?.name;
            var t = self?.parent;
            while (t?.parent is { } p && p.name != Ignore) t = t.parent;
            return t != null && t.name != Ignore ? $"{t.name}/{ret}" : ret;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Serialized<T>(this IModuleMap moduleMap, Unique unique) where T : Component
            => moduleMap.Get<SerialComponent<T>>(unique).Value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int FixedCapacity(this int src)
        {
            var dst = 4;
            while (dst < src) dst *= 2;
            return dst;
        }
    }
}
