using System.Globalization;
using System.Text;

namespace Snip.GoRegex;

/// <summary>
/// The names Go's <c>\p{...}</c> accepts (<c>regexp/syntax</c>'s <c>unicodeTable</c>): general categories and their
/// long aliases, <c>Any</c>, <c>Assigned</c>, <c>ASCII</c> and the scripts, matched ignoring case after the first letter and
/// ignoring <c>_</c>, <c>-</c> and spaces. Categories take their code points from .NET's Unicode tables.
/// </summary>
internal static class GoRegexUnicodeClasses
{
    private static readonly Dictionary<string, string> CategoryCodes = new(StringComparer.Ordinal)
    {
        ["C"] = "Cc Cf Cn Co Cs",
        ["Cc"] = "Cc",
        ["Cf"] = "Cf",
        ["Cn"] = "Cn",
        ["Co"] = "Co",
        ["Cs"] = "Cs",
        ["L"] = "Lu Ll Lt Lm Lo",
        ["Lc"] = "Lu Ll Lt",
        ["Ll"] = "Ll",
        ["Lm"] = "Lm",
        ["Lo"] = "Lo",
        ["Lt"] = "Lt",
        ["Lu"] = "Lu",
        ["M"] = "Mn Mc Me",
        ["Mc"] = "Mc",
        ["Me"] = "Me",
        ["Mn"] = "Mn",
        ["N"] = "Nd Nl No",
        ["Nd"] = "Nd",
        ["Nl"] = "Nl",
        ["No"] = "No",
        ["P"] = "Pc Pd Ps Pe Pi Pf Po",
        ["Pc"] = "Pc",
        ["Pd"] = "Pd",
        ["Pe"] = "Pe",
        ["Pf"] = "Pf",
        ["Pi"] = "Pi",
        ["Po"] = "Po",
        ["Ps"] = "Ps",
        ["S"] = "Sm Sc Sk So",
        ["Sc"] = "Sc",
        ["Sk"] = "Sk",
        ["Sm"] = "Sm",
        ["So"] = "So",
        ["Z"] = "Zs Zl Zp",
        ["Zl"] = "Zl",
        ["Zp"] = "Zp",
        ["Zs"] = "Zs",
        ["Any"] = "Cc Cf Cn Co Cs Lu Ll Lt Lm Lo Mn Mc Me Nd Nl No Pc Pd Ps Pe Pi Pf Po Sm Sc Sk So Zs Zl Zp",
        ["Assigned"] = "Cc Cf Co Cs Lu Ll Lt Lm Lo Mn Mc Me Nd Nl No Pc Pd Ps Pe Pi Pf Po Sm Sc Sk So Zs Zl Zp",
    };

    private static readonly Dictionary<string, string> CategoryAliases = new(StringComparer.Ordinal)
    {
        ["Cased_Letter"] = "Lc",
        ["Close_Punctuation"] = "Pe",
        ["Combining_Mark"] = "M",
        ["Connector_Punctuation"] = "Pc",
        ["Control"] = "Cc",
        ["Currency_Symbol"] = "Sc",
        ["Dash_Punctuation"] = "Pd",
        ["Decimal_Number"] = "Nd",
        ["Enclosing_Mark"] = "Me",
        ["Final_Punctuation"] = "Pf",
        ["Format"] = "Cf",
        ["Initial_Punctuation"] = "Pi",
        ["Letter"] = "L",
        ["Letter_Number"] = "Nl",
        ["Line_Separator"] = "Zl",
        ["Lowercase_Letter"] = "Ll",
        ["Mark"] = "M",
        ["Math_Symbol"] = "Sm",
        ["Modifier_Letter"] = "Lm",
        ["Modifier_Symbol"] = "Sk",
        ["Nonspacing_Mark"] = "Mn",
        ["Number"] = "N",
        ["Open_Punctuation"] = "Ps",
        ["Other"] = "C",
        ["Other_Letter"] = "Lo",
        ["Other_Number"] = "No",
        ["Other_Punctuation"] = "Po",
        ["Other_Symbol"] = "So",
        ["Paragraph_Separator"] = "Zp",
        ["Private_Use"] = "Co",
        ["Punctuation"] = "P",
        ["Separator"] = "Z",
        ["Space_Separator"] = "Zs",
        ["Spacing_Mark"] = "Mc",
        ["Surrogate"] = "Cs",
        ["Symbol"] = "S",
        ["Titlecase_Letter"] = "Lt",
        ["Unassigned"] = "Cn",
        ["Uppercase_Letter"] = "Lu",
        ["cntrl"] = "Cc",
        ["digit"] = "Nd",
        ["punct"] = "P",
    };

    // Go's two-letter code of each UnicodeCategory, in the enum's order.
    private static readonly string[] CodeByCategory =
    [
        "Lu", "Ll", "Lt", "Lm", "Lo", "Mn", "Mc", "Me", "Nd", "Nl", "No", "Zs", "Zl", "Zp", "Cc",
        "Cf", "Cs", "Co", "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po", "Sm", "Sc", "Sk", "So", "Cn",
    ];

    private static readonly Lazy<List<(int Lo, int Hi)>[]> RangesByCategory = new(BuildCategoryRanges);

    /// <summary>Looks up a class name.</summary>
    /// <param name="name">The name, without any leading <c>^</c>.</param>
    /// <param name="version">The Go release, which decides the script names.</param>
    /// <param name="set">The class's code points.</param>
    /// <returns><see langword="true"/> when Go knows the name.</returns>
    public static bool TryFind(string name, GoRegexVersion version, out GoRegexRuneSet set)
    {
        string canonical = Canonical(name);
        if (canonical == "Ascii")
        {
            set = GoRegexRuneSet.Of([(0, 0x7F)]);
            return true;
        }

        if (CategoryCodes.TryGetValue(AliasTarget(canonical), out string? codes))
        {
            set = GoRegexRuneSet.Of(codes.Split(' ').SelectMany(code => RangesByCategory.Value[Array.IndexOf(CodeByCategory, code)]));
            return true;
        }

        return GoRegexScripts.TryFind(canonical, version, out set);
    }

    /// <summary>Gives Go's <c>canonicalName</c>: the first letter upper case, the rest lower case, without <c>_</c>, <c>-</c> or spaces.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The canonical name.</returns>
    public static string Canonical(string name)
    {
        StringBuilder canonical = new(name.Length);
        foreach (char character in name.Where(character => character is not ('_' or '-' or ' ')))
        {
            canonical.Append(canonical.Length == 0 ? char.ToUpperInvariant(character) : char.ToLowerInvariant(character));
        }

        return canonical.ToString();
    }

    private static string AliasTarget(string canonical) =>
        CategoryAliases.FirstOrDefault(alias => Canonical(alias.Key) == canonical).Value ?? canonical;

    private static List<(int Lo, int Hi)>[] BuildCategoryRanges()
    {
        List<(int Lo, int Hi)>[] ranges = [.. Enum.GetValues<UnicodeCategory>().Select(_ => new List<(int Lo, int Hi)>())];
        for (int code = 0; code <= GoRegexRuneSet.MaxRune; code++)
        {
            List<(int Lo, int Hi)> category = ranges[(int)CharUnicodeInfo.GetUnicodeCategory(code)];
            if (category.Count > 0 && category[^1].Hi == code - 1)
            {
                category[^1] = (category[^1].Lo, code);
            }
            else
            {
                category.Add((code, code));
            }
        }

        return ranges;
    }
}
