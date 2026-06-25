using System;
using System.Collections.Generic;

namespace Burnbytes;

internal static class Extensions
{
    public static void ForEach<T>(this IEnumerable<T> enumarable, Action<T> action)
    {
        foreach (var item in enumarable)
        {
            action.Invoke(item);
        }
    }

    public static string ToReadableString(this long bytes)
    {
        var norm = new string[] { "bytes", "KB", "MB", "GB", "TB", "PB", "EB", "ZB", "YB" };
        var count = norm.Length - 1;
        decimal size = bytes;
        int x = 0;

        while (size >= 1000 && x < count)
        {
            size /= 1024;
            x++;
        }

        return string.Format($"{Math.Round(size, 2)} {norm[x]}", MidpointRounding.AwayFromZero);
    }

    public static string Format(this string @string, params object[] args) => string.Format(@string, args);
}
