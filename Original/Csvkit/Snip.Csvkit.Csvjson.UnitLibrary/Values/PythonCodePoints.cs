using System.Text;

namespace Snip.Csvkit.Csvjson.Values;

/// <summary>
/// A Python <c>str</c> as CPython indexes it: one element per code point, a surrogate pair joined into one and a
/// lone surrogate kept as itself, so positions in <c>json.loads</c>'s messages count as CPython counts them.
/// </summary>
internal static class PythonCodePoints
{
    /// <summary>The code points of <paramref name="text"/>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>One element per code point.</returns>
    public static int[] Of(string text)
    {
        List<int> codePoints = new(text.Length);
        for (int index = 0; index < text.Length; index++)
        {
            if (char.IsHighSurrogate(text[index]) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
            {
                codePoints.Add(char.ConvertToUtf32(text[index], text[index + 1]));
                index++;
                continue;
            }

            codePoints.Add(text[index]);
        }

        return [.. codePoints];
    }

    /// <summary>Appends one code point, a lone surrogate as its own UTF-16 unit.</summary>
    /// <param name="builder">The text being built.</param>
    /// <param name="codePoint">The code point.</param>
    public static void Append(StringBuilder builder, int codePoint)
    {
        if (codePoint is >= 0xD800 and <= 0xDFFF)
        {
            builder.Append((char)codePoint);
            return;
        }

        builder.Append(char.ConvertFromUtf32(codePoint));
    }
}
