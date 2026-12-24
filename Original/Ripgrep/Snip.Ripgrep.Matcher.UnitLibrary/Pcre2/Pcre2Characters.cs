using System.Globalization;
using System.Text;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// The classes PCRE2 10.45 names, and its case folding. Every class was compared with rg 16.0.0 for each Unicode character: .NET's
/// categories are the same as PCRE2's.
/// </summary>
internal static class Pcre2Characters
{
    // What .NET does not know everywhere: snip is built with InvariantGlobalization, which leaves out the first four, and the last two are new in Unicode 16.
    private static readonly Dictionary<int, int> AddedForms = new()
    {
        [0x17F] = 's',
        [0x1FD3] = 0x390,
        [0x1FE3] = 0x3B0,
        [0xFB05] = 0xFB06,
        [0xA7DC] = 0x19B,
        [0xA7CB] = 0x264,
    };

    /// <summary>The short name of each <see cref="UnicodeCategory"/>, in its order.</summary>
    private static readonly string[] CategoryNames =
    [
        "Lu", "Ll", "Lt", "Lm", "Lo", "Mn", "Mc", "Me", "Nd", "Nl", "No", "Zs", "Zl", "Zp", "Cc",
        "Cf", "Cs", "Co", "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po", "Sm", "Sc", "Sk", "So", "Cn",
    ];

    private static readonly CharacterSet HorizontalSpace =
        CharacterSet.Of((9, 9), (0x20, 0x20), (0xA0, 0xA0), (0x1680, 0x1680), (0x180E, 0x180E), (0x2000, 0x200A), (0x202F, 0x202F), (0x205F, 0x205F), (0x3000, 0x3000));

    private static readonly CharacterSet VerticalSpace = CharacterSet.Of((0xA, 0xD), (0x85, 0x85), (0x2028, 0x2029));
    private static readonly CharacterSet HexDigits = CharacterSet.Of(('0', '9'), ('A', 'F'), ('a', 'f'));

    // These come before the classes below, which are made from them.
    private static readonly Lazy<CharacterSet[]> Categories = new(ScanCategories);
    private static readonly Lazy<Dictionary<int, int[]>> CasePartners = new(FindCasePartners);

    /// <summary>The POSIX classes and the escapes <c>d</c>, <c>h</c>, <c>s</c>, <c>v</c> and <c>w</c>, as PCRE2 reads them in Unicode text.</summary>
    private static readonly Dictionary<string, Lazy<CharacterClass>> Unicode = new(StringComparer.Ordinal)
    {
        ["alnum"] = new(() => OfCategories("L", "N")),
        ["alpha"] = new(() => OfCategories("L")),
        ["ascii"] = new(() => CharacterClass.OfNamed(CharacterSet.Of((0, 0x7F)))),
        ["blank"] = new(() => CharacterClass.OfNamed(HorizontalSpace)),
        ["cntrl"] = new(() => OfCategories("Cc")),
        ["digit"] = new(() => OfCategories("Nd")),
        ["graph"] = new(() => CharacterClass.OfNamed(Graph)),
        ["lower"] = new(() => OfCategories("Ll")),
        ["print"] = new(() => CharacterClass.Union([CharacterClass.OfNamed(Graph), OfCategories("Zs"), CharacterClass.Of(CharacterSet.Of((0x180E, 0x180E)))])),
        ["punct"] = new(() => CharacterClass.Union([OfCategories("P"), CharacterClass.Of(CharacterSet.Of(('$', '$'), ('+', '+'), ('<', '>'), ('^', '^'), ('`', '`'), ('|', '|'), ('~', '~')))])),
        ["space"] = new(() => CharacterClass.OfNamed(CharacterSet.Of([.. HorizontalSpace.Ranges, .. VerticalSpace.Ranges, .. SetOf("Z").Ranges]))),
        ["upper"] = new(() => OfCategories("Lu")),
        ["vertical"] = new(() => CharacterClass.OfNamed(VerticalSpace)),
        ["word"] = new(() => OfCategories("L", "N", "Mn", "Pc")),
        ["xdigit"] = new(() => CharacterClass.OfNamed(CharacterSet.Of([.. HexDigits.Ranges, (0xFF10, 0xFF19), (0xFF21, 0xFF26), (0xFF41, 0xFF46)]))),
    };

    /// <summary>The same with <c>--no-unicode</c>.</summary>
    private static readonly Dictionary<string, CharacterClass> Ascii = new Dictionary<string, CharacterSet>(StringComparer.Ordinal)
    {
        ["alnum"] = CharacterSet.Of(('0', '9'), ('A', 'Z'), ('a', 'z')),
        ["alpha"] = CharacterSet.Of(('A', 'Z'), ('a', 'z')),
        ["ascii"] = CharacterSet.Of((0, 0x7F)),
        ["blank"] = CharacterSet.Of((9, 9), (' ', ' ')),
        ["cntrl"] = CharacterSet.Of((0, 0x1F), (0x7F, 0x7F)),
        ["digit"] = CharacterSet.Of(('0', '9')),
        ["graph"] = CharacterSet.Of(('!', '~')),
        ["lower"] = CharacterSet.Of(('a', 'z')),
        ["print"] = CharacterSet.Of((' ', '~')),
        ["punct"] = CharacterSet.Of(('!', '/'), (':', '@'), ('[', '`'), ('{', '~')),
        ["space"] = CharacterSet.Of((9, 0xD), (' ', ' ')),
        ["upper"] = CharacterSet.Of(('A', 'Z')),
        ["vertical"] = CharacterSet.Of((0xA, 0xD)),
        ["word"] = CharacterSet.Of(('0', '9'), ('A', 'Z'), ('_', '_'), ('a', 'z')),
        ["xdigit"] = HexDigits,
    }.ToDictionary(named => named.Key, named => CharacterClass.OfNamed(named.Value), StringComparer.Ordinal);

    private static CharacterSet Graph => CharacterSet.Of(
        new[] { "L", "M", "N", "P", "S" }.SelectMany(name => SetOf(name).Ranges)
            .Concat(CharacterSet.Of([.. ComplementOfFormat(), (0x61C, 0x61C), (0x180E, 0x180E), (0x2066, 0x2069)]).Complement(CharacterSet.LastCodePoint).Ranges));

    /// <summary>Any character.</summary>
    public static CharacterClass Any { get; } = CharacterClass.Of(CharacterSet.Of(), string.Empty).Negate();

    private static readonly CharacterClass NoLineFeed = CharacterClass.Of(CharacterSet.Of(('\n', '\n')), "\\n").Negate();
    private static readonly CharacterClass NoLineFeedOrCarriageReturn = CharacterClass.Of(CharacterSet.Of(('\n', '\n'), ('\r', '\r')), "\\r\\n").Negate();

    /// <summary>Any character but those that end a line.</summary>
    /// <param name="isCarriageReturnLineEnd">Whether a carriage return does.</param>
    public static CharacterClass NoLineEnd(bool isCarriageReturnLineEnd) => isCarriageReturnLineEnd ? NoLineFeedOrCarriageReturn : NoLineFeed;

    /// <summary>One character, with its other cases when case is ignored.</summary>
    /// <param name="codePoint">The character.</param>
    /// <param name="ignoresCase">Whether case is ignored.</param>
    /// <param name="isUnicode">Whether letters other than ASCII's have a case.</param>
    public static CharacterClass Literal(int codePoint, bool ignoresCase, bool isUnicode)
    {
        CharacterSet one = CharacterSet.Of((codePoint, codePoint));
        return CharacterClass.Of(ignoresCase ? Fold(one, isUnicode) : one);
    }

    /// <summary>The class behind a POSIX name, or behind an escape by the name of the POSIX class it equals.</summary>
    /// <param name="name">Such as <c>alpha</c>; <c>blank</c> is <c>\h</c>, and <c>vertical</c> is <c>\v</c>.</param>
    /// <param name="isUnicode">Whether it is not held to ASCII.</param>
    /// <returns>The class; null when PCRE2 has no class of that name.</returns>
    public static CharacterClass? Named(string name, bool isUnicode) =>
        isUnicode ? Unicode.GetValueOrDefault(name)?.Value : Ascii.GetValueOrDefault(name);

    /// <summary>The characters in any of several general categories.</summary>
    /// <param name="names">Their short names, of one or two letters.</param>
    public static CharacterClass OfCategories(params string[] names)
    {
        CharacterSet set = CharacterSet.Of(names.SelectMany(name => SetOf(name).Ranges));

        // .NET's C holds the halves of surrogate pairs.
        return names.Contains("C") ? CharacterClass.OfNamed(set) : CharacterClass.Of(set, string.Concat(names.Select(name => $"\\p{{{name}}}")));
    }

    /// <summary>The short name of a general category written in lowercase; null when there is none.</summary>
    /// <param name="lowercase">Its name in lowercase.</param>
    public static string? FindCategory(string lowercase)
    {
        string name = lowercase.Length > 0 ? char.ToUpperInvariant(lowercase[0]) + lowercase[1..] : lowercase;
        return name.Length is 1 or 2 && CategoryNames.Any(category => category.StartsWith(name, StringComparison.Ordinal)) ? name : null;
    }

    /// <summary>A set with every other case of each of its letters.</summary>
    /// <param name="set">The set.</param>
    /// <param name="isUnicode">Whether letters other than ASCII's have a case.</param>
    public static CharacterSet Fold(CharacterSet set, bool isUnicode)
    {
        List<(int First, int Last)> folded = [.. set.Ranges];
        foreach (int partner in CasedIn(set).SelectMany(letter => isUnicode ? CasePartners.Value[letter] : [letter ^ 0x20]))
        {
            folded.Add((partner, partner));
        }

        return CharacterSet.Of(folded);

        IEnumerable<int> CasedIn(CharacterSet all) => all.Ranges is [(int first, int last)] && first == last
            ? HasCase(first) ? [first] : []
            : (isUnicode ? CasePartners.Value.Keys : Enumerable.Range('A', 26).Concat(Enumerable.Range('a', 26))).Where(all.Contains);

        bool HasCase(int letter) => isUnicode ? CasePartners.Value.ContainsKey(letter) : letter < 0x80 && char.IsAsciiLetter((char)letter);
    }

    private static CharacterSet SetOf(string name) => CharacterSet.Of(
        CategoryNames.Zip(Categories.Value).Where(category => category.First.StartsWith(name, StringComparison.Ordinal)).SelectMany(category => category.Second.Ranges));

    private static IReadOnlyList<(int First, int Last)> ComplementOfFormat() => SetOf("Cf").Complement(CharacterSet.LastCodePoint).Ranges;

    /// <summary>Sorts all characters by category; the halves of surrogate pairs are left out.</summary>
    private static CharacterSet[] ScanCategories()
    {
        List<(int First, int Last)>[] ranges = [.. CategoryNames.Select(_ => new List<(int First, int Last)>())];
        int start = 0;
        for (int next = 1; next <= CharacterSet.LastCodePoint + 1; next++)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(start);
            if (next > CharacterSet.LastCodePoint || CharUnicodeInfo.GetUnicodeCategory(next) != category)
            {
                ranges[(int)category].Add((start, next - 1));
                start = next;
            }
        }

        ranges[(int)UnicodeCategory.Surrogate].Clear();
        return [.. ranges.Select(found => CharacterSet.Of(found))];
    }

    /// <summary>
    /// For each letter with a case, those it equals when case is ignored. Letters are partners when .NET gives them one uppercase or
    /// lowercase form; the pairs that .NET does not know everywhere are added.
    /// </summary>
    private static Dictionary<int, int[]> FindCasePartners()
    {
        Dictionary<int, int[]> partners = [];
        foreach (IGrouping<int, int> form in OfCategories("L", "M", "N", "So").Set.Ranges
            .SelectMany(range => Enumerable.Range(range.First, range.Last - range.First + 1))
            .GroupBy(CommonForm))
        {
            int[] letters = [.. form];
            foreach (int letter in letters.Length > 1 ? letters : [])
            {
                partners[letter] = letters;
            }
        }

        return partners;
    }

    // The lowercase form of the uppercase form is the same for all partners, so that of the Kelvin sign is k.
    private static int CommonForm(int letter) =>
        AddedForms.TryGetValue(letter, out int form) ? form : Rune.ToLowerInvariant(Rune.ToUpperInvariant(new Rune(letter))).Value;
}
