using System.Globalization;
using System.Text;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// What matches one character: the set of characters, and a short way to write those up to U+FFFF in a .NET class. Half a surrogate pair is
/// in no set, because PCRE2 has whole characters only.
/// </summary>
internal sealed class CharacterClass
{
    private const int FirstSupplementary = 0x10000;
    private const int LastBasic = 0xFFFF;
    private const string AnyLowSurrogate = "[\uDC00-\uDFFF]";
    private const string Surrogates = "\uD800-\uDFFF";
    private const string BodyMetaCharacters = "\\[]^";
    private const string PatternMetaCharacters = "\\*+?|{}[]()^$.# ";

    // What a negated class must not match, by what the texts hold.
    private static readonly string[] LeftOut = [string.Empty, Surrogates, SearchedText.InvalidBytes.ToString(), Surrogates + SearchedText.InvalidBytes];

    // What stands between "[" and "]", or between "[^" and "]".
    private readonly string body;
    private readonly bool isBodyNegated;
    private readonly Lazy<string> supplementary;

    // Made once: working out every other character takes time, and a pattern can ask for them many thousand times.
    private CharacterClass? negation;

    private CharacterClass(CharacterSet set, string body, bool isBodyNegated, bool isCompact)
    {
        IsCompact = isCompact;
        Set = set;
        this.body = body;
        this.isBodyNegated = isBodyNegated;
        supplementary = new Lazy<string>(() => WriteSupplementary(set));
    }

    /// <summary>The characters it matches.</summary>
    public CharacterSet Set { get; }

    /// <summary>Whether it matches one character only.</summary>
    public bool IsOneCharacter => IsOne(Set);

    /// <summary>Whether PCRE2 may hold it in a few bytes: a class with a name of its own, or one character more or less.</summary>
    public bool IsCompact { get; }

    /// <summary>A class of the characters in a set, which holds no half of a surrogate pair.</summary>
    /// <param name="set">The set.</param>
    public static CharacterClass Of(CharacterSet set) => new(set, WriteBody(set), isBodyNegated: false, isCompact: set.Ranges.Count == 0 || IsOne(set));

    /// <summary>A class of the characters in a set that .NET has a shorter way to write.</summary>
    /// <param name="set">The set, which holds no half of a surrogate pair.</param>
    /// <param name="shorthand">How .NET writes those of its characters that are not past U+FFFF, inside a class.</param>
    public static CharacterClass Of(CharacterSet set, string shorthand) => new(set, shorthand, isBodyNegated: false, isCompact: true);

    /// <summary>A class PCRE2 has a name for.</summary>
    /// <param name="set">Its characters, without halves of surrogate pairs.</param>
    public static CharacterClass OfNamed(CharacterSet set) => Of(set, WriteBody(set));

    /// <summary>A class of the characters in any of several classes.</summary>
    /// <param name="classes">The classes.</param>
    public static CharacterClass Union(IReadOnlyCollection<CharacterClass> classes)
    {
        // Once each: a class written over and over in one class would make the expression huge.
        CharacterClass[] distinct = [.. classes.Distinct()];
        return new(
            CharacterSet.Of(distinct.SelectMany(one => one.Set.Ranges)),
            string.Concat(distinct.Select(one => one.isBodyNegated ? WriteBody(one.Set) : one.body)),
            isBodyNegated: false,
            distinct.All(one => one.IsCompact));
    }

    /// <summary>Every character that a set does not hold. Halves of surrogate pairs are left out.</summary>
    /// <param name="set">The set.</param>
    public static CharacterSet ComplementOf(CharacterSet set) =>
        CharacterSet.Of([.. set.Ranges, (0xD800, 0xDFFF)]).Complement(CharacterSet.LastCodePoint);

    /// <summary>A class of every other character.</summary>
    public CharacterClass Negate() => negation ??= new(ComplementOf(Set), body, !isBodyNegated, IsCompact);

    /// <summary>Writes the class as a .NET expression that a quantifier can follow.</summary>
    /// <param name="text">What the texts to match can hold.</param>
    public string Write(TextKinds text)
    {
        if (IsOneCharacter)
        {
            return WriteCharacter(Set.Ranges[0].First, text);
        }

        string basic = WriteBasic(text);
        return text.HasFlag(TextKinds.Supplementary) && supplementary.Value.Length > 0 ? $"(?:{basic}|{supplementary.Value})" : basic;
    }

    private static bool IsOne(CharacterSet set) => set.Ranges is [(int first, int last)] && first == last;

    private static string WriteCharacter(int codePoint, TextKinds text)
    {
        if (codePoint == SearchedText.InvalidBytes && text.HasFlag(TextKinds.Invalid))
        {
            return "(?!)";
        }

        string character = char.ConvertFromUtf32(codePoint);
        return character.Length > 1 ? $"(?:{character})" : Escape(character[0], PatternMetaCharacters);
    }

    private string WriteBasic(TextKinds text)
    {
        if (isBodyNegated)
        {
            string left = LeftOut[(int)text];
            return body.Length + left.Length == 0 ? "[\\s\\S]" : $"[^{body}{left}]";
        }

        if (body.Length == 0)
        {
            return "(?!)";
        }

        return text.HasFlag(TextKinds.Invalid) && Set.Contains(SearchedText.InvalidBytes) ? $"[{body}-[{SearchedText.InvalidBytes}]]" : $"[{body}]";
    }

    private static string WriteBody(CharacterSet set)
    {
        StringBuilder written = new();
        foreach ((int first, int last) in set.Ranges.TakeWhile(range => range.First <= LastBasic))
        {
            AppendRange(written, (char)first, (char)Math.Min(last, LastBasic));
        }

        return written.ToString();
    }

    private static void AppendRange(StringBuilder written, char first, char last)
    {
        written.Append(EscapeInClass(first));
        if (last > first)
        {
            written.Append('-').Append(EscapeInClass(last));
        }
    }

    /// <summary>The characters past U+FFFF as surrogate pairs, in alternatives with one first half or with every second half.</summary>
    private static string WriteSupplementary(CharacterSet set)
    {
        StringBuilder whole = new();
        SortedDictionary<char, StringBuilder> partial = [];
        foreach ((int first, int last) in set.Ranges.Where(range => range.Last >= FirstSupplementary))
        {
            AddPairs(Math.Max(first, FirstSupplementary), last, whole, partial);
        }

        IEnumerable<string> alternatives = partial.Select(pair => $"{pair.Key}[{pair.Value}]");
        string written = string.Join('|', whole.Length > 0 ? alternatives.Prepend($"[{whole}]{AnyLowSurrogate}") : alternatives);

        // Most characters are no surrogates, and are then compared once instead of with every alternative.
        return partial.Count > 1 ? $"(?=[\uD800-\uDBFF])(?:{written})" : written;
    }

    private static void AddPairs(int first, int last, StringBuilder whole, SortedDictionary<char, StringBuilder> partial)
    {
        while (first <= last)
        {
            string from = char.ConvertFromUtf32(first);
            int end = Math.Min(last, first | 0x3FF);
            if (end - first == 0x3FF)
            {
                // All second halves: go on to the last first half of which that is so.
                end = Math.Max(end, ((last + 1) & ~0x3FF) - 1);
                AppendRange(whole, from[0], char.ConvertFromUtf32(end)[0]);
            }
            else
            {
                partial.TryAdd(from[0], new StringBuilder());
                AppendRange(partial[from[0]], from[1], char.ConvertFromUtf32(end)[1]);
            }

            first = end + 1;
        }
    }

    // .NET takes an escaped hyphen for a character that starts no range.
    private static string EscapeInClass(char character) => character == '-' ? "\\x2D" : Escape(character, BodyMetaCharacters);

    private static string Escape(char character, string metaCharacters) => character switch
    {
        _ when metaCharacters.Contains(character) => "\\" + character,

        // A control character is the same written out, and an expression with it in is easier to read.
        < ' ' => string.Create(CultureInfo.InvariantCulture, $"\\x{(int)character:X2}"),
        _ => character.ToString(),
    };
}
