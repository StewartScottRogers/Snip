using System.Text;

namespace Snip.Fzf.Algorithm;

/// <summary>The few Go <c>unicode</c> package answers fzf's algorithms rely on, on code points.</summary>
internal static class GoUnicode
{
    /// <summary>Go's <c>unicode.IsSpace</c>: the Latin-1 white space set, or the Unicode White_Space property above it.</summary>
    /// <param name="rune">A Unicode scalar value.</param>
    /// <returns>Whether the rune is white space.</returns>
    public static bool IsSpace(int rune) =>
        rune <= 0xFF ? LatinSpaces.Contains((char)rune, StringComparison.Ordinal) : Rune.IsWhiteSpace(new Rune(rune));

    private const string LatinSpaces = " \t\n\v\f\r\u0085\u00A0";

    /// <summary>Go's <c>unicode.ToLower</c>: the simple lower-case mapping.</summary>
    /// <param name="rune">A Unicode scalar value.</param>
    /// <returns>The lower-case rune.</returns>
    public static int ToLower(int rune) => Rune.ToLowerInvariant(new Rune(rune)).Value;

    /// <summary>Splits <paramref name="text"/> into its Unicode scalar values, as Go's <c>[]rune(text)</c> does.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The code points.</returns>
    public static int[] ToRunes(string text)
    {
        List<int> runes = new(text.Length);
        foreach (Rune rune in text.EnumerateRunes())
        {
            runes.Add(rune.Value);
        }

        return [.. runes];
    }
}
