#nullable enable
using System.Collections.Generic;

namespace RamenSea.Foundation.Extensions
{
    public static class DictionaryExtensions
    {
        public static TValue? GetDefault<TKey, TValue>(this Dictionary<TKey, TValue> d, TKey key) where TKey : notnull
        {
            if (d.ContainsKey(key))
            {
                return d[key];
            }

            return default;
        }

        public static TValue? GetNullable<TKey, TValue>(this Dictionary<TKey, TValue> d, TKey key) where TKey : notnull where TValue : class
        {
            if (d.TryGetValue(key, out var nullable))
            {
                return nullable;
            }

            return null;
        }
    }
}
