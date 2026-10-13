using Android.Util;

namespace System;

public static class SystemExtensions
{
    public static int ToDp(this int value, DisplayMetrics displayMetrics)
    {
        return (int)TypedValue.ApplyDimension(ComplexUnitType.Dip, value, displayMetrics);
    }

    /// <summary>
    /// Convert the <see cref="IEnumerable{T}"/> of <see cref="char"/>
    /// to a <see langword="string"/> or <see langword="null"/>
    /// </summary>
    public static string? String(this IEnumerable<char>? text)
    {
        return text is { } ? string.Concat(text) : null;
    }
}
