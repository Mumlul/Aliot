using System.Collections.Generic;

namespace Aliot.Helpers;

public static class CollectionExtensions
{
    public static void ReplaceWith<T>(this ICollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
            target.Add(item);
    }
}