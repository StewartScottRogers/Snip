using System.Globalization;
using System.Text;

namespace Snip.Gdu.Scanner.Filters.GoRegex;

/// <summary>
/// The names Go's <c>\p{...}</c> accepts (<c>regexp/syntax</c>'s <c>unicodeTable</c>, Go 1.27): general categories and their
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

    private static readonly string[] Scripts =
    [
        "Adlam", "Ahom", "Anatolian_Hieroglyphs", "Arabic", "Armenian", "Avestan", "Balinese", "Bamum", "Bassa_Vah", "Batak",
        "Bengali", "Beria_Erfe", "Bhaiksuki", "Bopomofo", "Brahmi", "Braille", "Buginese", "Buhid", "Canadian_Aboriginal",
        "Carian", "Caucasian_Albanian", "Chakma", "Cham", "Cherokee", "Chorasmian", "Common", "Coptic", "Cuneiform", "Cypriot",
        "Cypro_Minoan", "Cyrillic", "Deseret", "Devanagari", "Dives_Akuru", "Dogra", "Duployan", "Egyptian_Hieroglyphs",
        "Elbasan", "Elymaic", "Ethiopic", "Garay", "Georgian", "Glagolitic", "Gothic", "Grantha", "Greek", "Gujarati",
        "Gunjala_Gondi", "Gurmukhi", "Gurung_Khema", "Han", "Hangul", "Hanifi_Rohingya", "Hanunoo", "Hatran", "Hebrew",
        "Hiragana", "Imperial_Aramaic", "Inherited", "Inscriptional_Pahlavi", "Inscriptional_Parthian", "Javanese", "Kaithi",
        "Kannada", "Katakana", "Kawi", "Kayah_Li", "Kharoshthi", "Khitan_Small_Script", "Khmer", "Khojki", "Khudawadi",
        "Kirat_Rai", "Lao", "Latin", "Lepcha", "Limbu", "Linear_A", "Linear_B", "Lisu", "Lycian", "Lydian", "Mahajani",
        "Makasar", "Malayalam", "Mandaic", "Manichaean", "Marchen", "Masaram_Gondi", "Medefaidrin", "Meetei_Mayek",
        "Mende_Kikakui", "Meroitic_Cursive", "Meroitic_Hieroglyphs", "Miao", "Modi", "Mongolian", "Mro", "Multani", "Myanmar",
        "Nabataean", "Nag_Mundari", "Nandinagari", "New_Tai_Lue", "Newa", "Nko", "Nushu", "Nyiakeng_Puachue_Hmong", "Ogham",
        "Ol_Chiki", "Ol_Onal", "Old_Hungarian", "Old_Italic", "Old_North_Arabian", "Old_Permic", "Old_Persian", "Old_Sogdian",
        "Old_South_Arabian", "Old_Turkic", "Old_Uyghur", "Oriya", "Osage", "Osmanya", "Pahawh_Hmong", "Palmyrene",
        "Pau_Cin_Hau", "Phags_Pa", "Phoenician", "Psalter_Pahlavi", "Rejang", "Runic", "Samaritan", "Saurashtra", "Sharada",
        "Shavian", "Siddham", "Sidetic", "SignWriting", "Sinhala", "Sogdian", "Sora_Sompeng", "Soyombo", "Sundanese",
        "Sunuwar", "Syloti_Nagri", "Syriac", "Tagalog", "Tagbanwa", "Tai_Le", "Tai_Tham", "Tai_Viet", "Tai_Yo", "Takri",
        "Tamil", "Tangsa", "Tangut", "Telugu", "Thaana", "Thai", "Tibetan", "Tifinagh", "Tirhuta", "Todhri", "Tolong_Siki",
        "Toto", "Tulu_Tigalari", "Ugaritic", "Vai", "Vithkuqi", "Wancho", "Warang_Citi", "Yezidi", "Yi", "Zanabazar_Square",
    ];

    // Go's two-letter code of each UnicodeCategory, in the enum's order.
    private static readonly string[] CodeByCategory =
    [
        "Lu", "Ll", "Lt", "Lm", "Lo", "Mn", "Mc", "Me", "Nd", "Nl", "No", "Zs", "Zl", "Zp", "Cc",
        "Cf", "Cs", "Co", "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po", "Sm", "Sc", "Sk", "So", "Cn",
    ];

    private static readonly Lazy<List<(int Lo, int Hi)>[]> RangesByCategory = new(BuildCategoryRanges);

    private static readonly Lazy<HashSet<string>> CanonicalScripts = new(() => [.. Scripts.Select(Canonical)]);

    /// <summary>What a <c>\p{...}</c> name names.</summary>
    public enum Kind
    {
        /// <summary>No class Go knows.</summary>
        Unknown,

        /// <summary>A general category, an alias of one, <c>Any</c>, <c>Assigned</c> or <c>ASCII</c>.</summary>
        Category,

        /// <summary>A script, such as <c>Greek</c>, which Snip cannot match yet.</summary>
        Script,
    }

    /// <summary>Looks up a class name.</summary>
    /// <param name="name">The name, without any leading <c>^</c>.</param>
    /// <param name="set">The class's code points, when it is a category.</param>
    /// <returns>What the name names.</returns>
    public static Kind Lookup(string name, out GoRegexRuneSet set)
    {
        string canonical = Canonical(name);
        set = GoRegexRuneSet.Of([]);
        if (canonical == "Ascii")
        {
            set = GoRegexRuneSet.Of([(0, 0x7F)]);
            return Kind.Category;
        }

        if (CategoryCodes.TryGetValue(AliasTarget(canonical), out string? codes))
        {
            set = GoRegexRuneSet.Of(codes.Split(' ').SelectMany(code => RangesByCategory.Value[Array.IndexOf(CodeByCategory, code)]));
            return Kind.Category;
        }

        return CanonicalScripts.Value.Contains(canonical) ? Kind.Script : Kind.Unknown;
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
