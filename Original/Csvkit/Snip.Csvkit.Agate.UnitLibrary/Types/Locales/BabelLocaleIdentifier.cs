using System.Globalization;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Locales;

/// <summary>
/// Babel 2.19.0's <c>parse_locale(identifier, sep='_')</c> (<c>babel/core.py</c>, lines 1283-1381), with the
/// <c>str</c> methods it calls (<c>isalpha</c>, <c>isdigit</c>, <c>upper</c>, <c>title</c>) counted in code points.
/// </summary>
public static class BabelLocaleIdentifier
{
    /// <summary>
    /// Ports <c>parse_locale</c>: drops <c>.encoding</c>, keeps <c>@modifier</c>, lowers the language (letters only),
    /// title-cases a four-letter script, upper-cases a two-letter territory or keeps a three-digit one, and
    /// upper-cases a variant; anything left over is a <c>ValueError</c>.
    /// </summary>
    /// <param name="identifier">The identifier, such as <c>de_DE.UTF-8@euro</c>.</param>
    /// <returns>The parts, such as <c>('de', 'DE', None, None, 'euro')</c>.</returns>
    /// <exception cref="PythonException"><c>ValueError</c>, as <c>parse_locale</c> raises it.</exception>
    public static BabelLocaleParts ParseLocale(string? identifier)
    {
        if (string.IsNullOrEmpty(identifier))
        {
            throw new PythonException("ValueError", "empty locale identifier");
        }

        (identifier, string modifier) = Partition(identifier, '@');
        identifier = Partition(identifier, '.').Head;

        List<string> parts = [.. identifier.Split('_')];
        string language = PythonStrings.Lower(parts[0]);
        parts.RemoveAt(0);
        if (!IsAlpha(language))
        {
            throw new PythonException("ValueError", $"expected only letters, got {PythonText.Repr(language)}");
        }

        string? script = TakeScript(parts);
        string? territory = TakeTerritory(parts);
        string? variant = TakeVariant(parts);
        if (parts.Count > 0)
        {
            throw new PythonException("ValueError", $"{PythonText.Repr(identifier)} is not a valid locale identifier");
        }

        return new BabelLocaleParts(language, territory, script, variant, modifier.Length == 0 ? null : modifier);
    }

    /// <summary>Ports <c>str.partition(separator)</c>: the text before the first separator and the text after it.</summary>
    internal static (string Head, string Tail) Partition(string text, char separator)
    {
        int index = text.IndexOf(separator, StringComparison.Ordinal);
        return index < 0 ? (text, string.Empty) : (text[..index], text[(index + 1)..]);
    }

    /// <summary>Ports <c>str.isalpha()</c>: not empty, and every code point a letter (<c>Lu</c>, <c>Ll</c>, <c>Lt</c>, <c>Lm</c>, <c>Lo</c>).</summary>
    internal static bool IsAlpha(string text) => text.Length > 0 && text.EnumerateRunes().All(Rune.IsLetter);

    /// <summary>Ports <c>str.isdigit()</c>: not empty, and every code point has a digit value (decimal or other digit).</summary>
    internal static bool IsDigit(string text)
    {
        if (text.Length == 0)
        {
            return false;
        }

        for (int index = 0; index < text.Length; index += char.IsSurrogatePair(text, index) ? 2 : 1)
        {
            if (CharUnicodeInfo.GetDigitValue(text, index) < 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Ports <c>str.upper()</c> with each code point's simple upper-case mapping.</summary>
    internal static string Upper(string text) => text.ToUpperInvariant();

    /// <summary>
    /// Ports <c>str.title()</c> with simple mappings: a cased code point after a cased one is lowered, any other
    /// cased code point is raised; an uncased one is kept and starts the next word.
    /// </summary>
    internal static string Title(string text)
    {
        StringBuilder builder = new(text.Length);
        bool previousIsCased = false;
        foreach (Rune rune in text.EnumerateRunes())
        {
            builder.Append(previousIsCased ? Rune.ToLowerInvariant(rune).ToString() : Rune.ToUpperInvariant(rune).ToString());
            previousIsCased = IsCased(rune);
        }

        return builder.ToString();
    }

    private static bool IsCased(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter;

    private static int Length(string text) => text.EnumerateRunes().Count();

    private static string FirstCodePoint(string text) => Rune.GetRuneAt(text, 0).ToString();

    /// <summary>Lines 1352-1353: a first part of four letters is the script, title-cased.</summary>
    private static string? TakeScript(List<string> parts)
    {
        if (parts.Count == 0 || Length(parts[0]) != 4 || !IsAlpha(parts[0]))
        {
            return null;
        }

        string script = Title(parts[0]);
        parts.RemoveAt(0);
        return script;
    }

    /// <summary>Lines 1355-1359: a first part of two letters (upper-cased) or three digits is the territory.</summary>
    private static string? TakeTerritory(List<string> parts)
    {
        if (parts.Count == 0)
        {
            return null;
        }

        string part = parts[0];
        string? territory = Length(part) == 2 && IsAlpha(part) ? Upper(part) : ThreeDigitTerritory(part);
        if (territory is not null)
        {
            parts.RemoveAt(0);
        }

        return territory;
    }

    private static string? ThreeDigitTerritory(string part) => Length(part) == 3 && IsDigit(part) ? part : null;

    /// <summary>
    /// Lines 1361-1367: when the first part left is four characters starting with a digit, or five or more
    /// starting with a letter, the <em>last</em> part is popped and upper-cased as the variant.
    /// </summary>
    private static string? TakeVariant(List<string> parts)
    {
        if (parts.Count == 0 || !LooksLikeVariant(parts[0]))
        {
            return null;
        }

        string variant = Upper(parts[^1]);
        parts.RemoveAt(parts.Count - 1);
        return variant;
    }

    private static bool LooksLikeVariant(string part)
    {
        int length = Length(part);
        return (length == 4 && IsDigit(FirstCodePoint(part))) || (length >= 5 && IsAlpha(FirstCodePoint(part)));
    }
}
