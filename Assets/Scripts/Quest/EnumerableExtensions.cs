using System.Collections.Generic;
using System.Runtime.CompilerServices;

public static class EnumerableExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Front<TSource>(this List<TSource> source)
    {
        return source[0];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TSource Front<TSource>(this IEnumerable<TSource> source)
    {
        using IEnumerator<TSource> enumerator = source.GetEnumerator();
        return enumerator.MoveNext() ? enumerator.Current : default;
    }
}