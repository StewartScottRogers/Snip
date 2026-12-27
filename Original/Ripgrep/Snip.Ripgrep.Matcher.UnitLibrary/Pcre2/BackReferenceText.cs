using System.Text;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// Prepares text for a pattern with a backreference that ignores case. .NET's own backreference leaves some letters out, such as <c>ς</c>
/// for <c>σ</c>. So all forms of a letter become one, which nothing else in the pattern can tell from the others. No character changes its
/// length, so matches lie where they do in the text itself.
/// </summary>
internal sealed class BackReferenceText
{
    // A whole text is asked for once for each match in it.
    [ThreadStatic]
    private static (BackReferenceText? Owner, string? Text, string Unified) latest;

    // Without the letters of ASCII, all of which .NET knows, so that most text stays as it is.
    private readonly Dictionary<int, Rune> firstForms;

    private BackReferenceText(IReadOnlyCollection<Pcre2Character> classes) =>
        firstForms = CaseFolding.Letters
            .Where(letter => letter > 0x7F && CaseFolding.FormsOf(letter)[0] != letter && !classes.Any(one => Splits(one, letter)))
            .ToDictionary(letter => letter, letter => new Rune(CaseFolding.FormsOf(letter)[0]));

    /// <summary>Finds out whether a pattern needs this.</summary>
    /// <param name="pattern">The pattern, in which letters outside ASCII have a case.</param>
    /// <returns>Null when no backreference ignores case, or another heeds it and so has to see the text itself.</returns>
    public static BackReferenceText? For(Pcre2Pattern pattern)
    {
        List<Pcre2Node> parts = PartsOf(pattern.Root);
        List<Pcre2BackReference> references = [.. parts.OfType<Pcre2BackReference>()];
        return references.Count > 0 && references.All(reference => reference.IgnoresCase)
            ? new BackReferenceText([.. parts.OfType<Pcre2Character>()])
            : null;
    }

    /// <summary>A part, all parts in it, and the look-arounds of conditions.</summary>
    private static List<Pcre2Node> PartsOf(Pcre2Node root)
    {
        List<Pcre2Node> parts = [root];
        for (int index = 0; index < parts.Count; index++)
        {
            parts.AddRange(Pcre2Lengths.PartsOf(parts[index]));
            if (parts[index] is Pcre2Conditional { LookAround: Pcre2Node condition })
            {
                parts.Add(condition);
            }
        }

        return parts;
    }

    /// <summary>The text with one form of each letter. A letter of which the pattern takes some forms and not others stays as it is.</summary>
    /// <param name="text">The text.</param>
    public string Unify(string text)
    {
        if (!ReferenceEquals(latest.Text, text) || latest.Owner != this)
        {
            latest = (this, text, Ascii.IsValid(text) ? text : Replace(text));
        }

        return latest.Unified;
    }

    private static bool Splits(Pcre2Character one, int letter) =>
        CaseFolding.FormsOf(letter).Select(one.Characters.Set.Contains).Distinct().Count() > 1;

    private string Replace(string text)
    {
        char[] unified = text.ToCharArray();
        for (int index = 0; index < unified.Length; index++)
        {
            if (Rune.TryGetRuneAt(text, index, out Rune letter) && firstForms.TryGetValue(letter.Value, out Rune first))
            {
                first.EncodeToUtf16(unified.AsSpan(index));
            }
        }

        return new string(unified);
    }
}
