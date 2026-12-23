using System.Text;

namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// Reads and writes text as Unicode code points, the unit CPython's <c>str</c> counts in: a surrogate
/// pair is one code point and a lone surrogate is kept as its own value.
/// </summary>
public static class CodePoints
{
    /// <summary>Splits <paramref name="text"/> into its code points.</summary>
    /// <param name="text">The text to split.</param>
    /// <returns>The code points, in order.</returns>
    public static List<int> Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<int> codePoints = new(text.Length);
        for (int index = 0; index < text.Length; index++)
        {
            char current = text[index];
            if (char.IsHighSurrogate(current) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
            {
                codePoints.Add(char.ConvertToUtf32(current, text[index + 1]));
                index++;
            }
            else
            {
                codePoints.Add(current);
            }
        }

        return codePoints;
    }

    /// <summary>Appends one code point to <paramref name="builder"/>.</summary>
    /// <param name="builder">The builder to append to.</param>
    /// <param name="codePoint">The code point; a lone surrogate is appended as itself.</param>
    public static void Append(StringBuilder builder, int codePoint)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (codePoint > char.MaxValue)
        {
            builder.Append(char.ConvertFromUtf32(codePoint));
        }
        else
        {
            builder.Append((char)codePoint);
        }
    }

    /// <summary>Gets one code point as text.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The code point's text.</returns>
    public static string ToText(int codePoint)
    {
        StringBuilder builder = new(2);
        Append(builder, codePoint);
        return builder.ToString();
    }
}
