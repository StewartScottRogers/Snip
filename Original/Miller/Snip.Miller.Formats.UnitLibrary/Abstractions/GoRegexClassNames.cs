using System.Text.RegularExpressions;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>The class names mlr 6.24.0's Go 1.26 regular expressions accept in <c>[:name:]</c> and <c>\p{name}</c>, each measured with the pinned binary.</summary>
internal static class GoRegexClassNames
{
    private static readonly Regex PosixName = new(@"\A\^?(?:alnum|alpha|ascii|blank|cntrl|digit|graph|lower|print|punct|space|upper|word|xdigit)\z", RegexOptions.CultureInvariant);

    // Scripts whose names have an underscore in Unicode (Old_Italic) are not here: this Go refuses them however they are written.
    private static readonly HashSet<string> UnicodeNames = new(
        (
            "C Cc Cf Cn Co Cs L LC Ll Lm Lo Lt Lu M Mc Me Mn N Nd Nl No P Pc Pd Pe Pf Pi Po Ps S Sc Sk Sm So Z Zl Zp Zs "
            + "Any ASCII Assigned "
            + "CasedLetter ClosePunctuation Cntrl CombiningMark ConnectorPunctuation Control CurrencySymbol DashPunctuation "
            + "DecimalNumber Digit EnclosingMark FinalPunctuation Format InitialPunctuation Letter LetterNumber LineSeparator "
            + "LowercaseLetter Mark MathSymbol ModifierLetter ModifierSymbol NonspacingMark Number OpenPunctuation Other "
            + "OtherLetter OtherNumber OtherPunctuation OtherSymbol ParagraphSeparator PrivateUse Punct Punctuation Separator "
            + "SpaceSeparator SpacingMark Surrogate Symbol TitlecaseLetter Unassigned UppercaseLetter "
            + "Adlam Ahom Arabic Armenian Avestan Balinese Bamum Batak Bengali Bhaiksuki Bopomofo Brahmi Braille Buginese Buhid "
            + "Carian Chakma Cham Cherokee Chorasmian Common Coptic Cuneiform Cypriot Cyrillic Deseret Devanagari Dogra Duployan "
            + "Elbasan Elymaic Ethiopic Georgian Glagolitic Gothic Grantha Greek Gujarati Gurmukhi Han Hangul Hanunoo Hatran "
            + "Hebrew Hiragana Inherited Javanese Kaithi Kannada Katakana Kawi Kharoshthi Khmer Khojki Khudawadi Lao Latin Lepcha "
            + "Limbu Lisu Lycian Lydian Mahajani Makasar Malayalam Mandaic Manichaean Marchen Medefaidrin Miao Modi Mongolian Mro "
            + "Multani Myanmar Nabataean Nandinagari Newa Nko Nushu Ogham Oriya Osage Osmanya Palmyrene Phoenician Rejang Runic "
            + "Samaritan Saurashtra Sharada Shavian Siddham Sinhala Sogdian Soyombo Sundanese Syriac Tagalog Tagbanwa Takri Tamil "
            + "Tangsa Tangut Telugu Thaana Thai Tibetan Tifinagh Tirhuta Toto Ugaritic Vai Vithkuqi Wancho Yezidi Yi")
        .Split(' '),
        StringComparer.OrdinalIgnoreCase);

    /// <summary>Tells whether <c>[:name:]</c> names a class.</summary>
    /// <param name="name">The text between the colons, with any leading <c>^</c>.</param>
    /// <returns><see langword="true"/> when Go knows the name.</returns>
    public static bool IsPosix(string name) => PosixName.IsMatch(name);

    /// <summary>Tells whether <c>\p{name}</c> names a category or script, ignoring case, spaces, <c>_</c> and <c>-</c>.</summary>
    /// <param name="name">The text between the braces, with any leading <c>^</c>.</param>
    /// <returns><see langword="true"/> when Go knows the name.</returns>
    public static bool IsUnicode(string name) =>
        UnicodeNames.Contains(string.Concat((name.StartsWith('^') ? name[1..] : name).Split(' ', '_', '-')));
}
