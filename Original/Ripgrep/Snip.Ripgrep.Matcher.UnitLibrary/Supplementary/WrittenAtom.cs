using System.Globalization;
using System.Text.RegularExpressions;
using Snip.DotNetRegex;
using Snip.RustRegex;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Supplementary;

/// <summary>
/// A part of an expression that matches one character, such as <c>.</c>, <c>\W</c> or <c>[^a\U0001F600]</c>, and which characters past U+FFFF
/// ripgrep finds with it.
/// </summary>
internal sealed class WrittenAtom
{
    private const int First = char.MaxValue + 1;
    private const string AnyCharacter = "[\\s\\S]";

    /// <summary>
    /// The parts that need no character of their own put in: one character up to U+FFFF, and a class of such characters that is not negated.
    /// </summary>
    private static readonly Regex Basic = new(@"^(?:[^.\\\[]|\\[^wWdDsSpPBU]|\\u[0-9A-F]{4}|\[(?:\\u[0-9A-F]{4}|[^\\^\[\]])+\])$", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private static readonly Regex Member = new(
        @"\\U(?<first>[0-9A-F]{8})(?:-\\U(?<last>[0-9A-F]{8}))?|\\(?<sign>[pP])\{(?<property>[^}]*)\}|\\(?<perl>[wWdDsS])|\\.",
        RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private static readonly CharacterSet All = CharacterSet.Of((First, CharacterSet.LastCodePoint));

    private static readonly int[] Letters = [.. CaseFolding.Letters.Where(letter => letter >= First)];

    private readonly string rest;
    private readonly bool isPositiveClass;

    private WrittenAtom(string rest, CharacterSet characters, bool isPositiveClass)
    {
        this.rest = rest;
        this.isPositiveClass = isPositiveClass;
        Characters = characters;
    }

    /// <summary>The characters past U+FFFF it matches.</summary>
    public CharacterSet Characters { get; }

    /// <summary>
    /// Whether text with characters past U+FFFF can be searched for a part as .NET reads it, two characters for each of them. One written whole, such as
    /// <c>\U0001F600</c>, is then the pair, which has no other case and cannot be repeated after the white space of <c>(?x)</c>.
    /// </summary>
    /// <param name="token">A piece of an expression.</param>
    public static bool IsBasic(PatternToken token) =>
        token.Atom is not PatternAtom atom
        || atom.IsAnchor
        || Basic.IsMatch(atom.Text)
        || (IsWhole(atom.Text) && (token.Options & (RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)) == RegexOptions.None);

    /// <summary>Reads a part.</summary>
    /// <param name="text">How it is written.</param>
    /// <param name="ignoresCase">Whether letters match in every form.</param>
    /// <returns>The part; null when it is a boundary or matches no character past U+FFFF whatever these are written as.</returns>
    public static WrittenAtom? Read(string text, bool ignoresCase)
    {
        if (text == ".")
        {
            return new WrittenAtom(text, All, isPositiveClass: false);
        }

        if (text[0] == '[')
        {
            return ReadClass(ClassSubtraction.Written.Match(text), ignoresCase);
        }

        return text == "\\B" || Basic.IsMatch(text) ? null : new WrittenAtom(IsWhole(text) ? string.Empty : text, SetOf(text, ignoresCase), isPositiveClass: false);
    }

    /// <summary>Writes it with characters that stand for those past U+FFFF, all of them surrogates.</summary>
    /// <param name="matched">Those it matches, as members of a class.</param>
    /// <param name="others">Those it does not match.</param>
    public string Write(string matched, string others)
    {
        if (rest.Length == 0)
        {
            return $"[{matched}]";
        }

        // Of the parts of an expression only these match surrogates, and each of them matches all: . and what is negated.
        if (Regex.IsMatch("\uD800", rest, RegexOptions.CultureInvariant))
        {
            return others.Length == 0 ? rest : ClassSubtraction.LeaveOut(rest, others);
        }

        return matched.Length == 0 ? rest : Add(matched);
    }

    private string Add(string matched)
    {
        if (rest[0] == '\\')
        {
            return $"[{rest}{matched}]";
        }

        return isPositiveClass ? $"{rest[..^1]}{matched}]" : $"(?:{rest}|[{matched}])";
    }

    private static bool IsWhole(string text) => text.StartsWith("\\U", StringComparison.Ordinal);

    private static WrittenAtom ReadClass(Match written, bool ignoresCase)
    {
        bool isNegated = written.Groups["sign"].Length > 0;
        Group left = written.Groups["left"];
        CharacterSet members = SetOf(written.Groups["body"].Value, ignoresCase);
        CharacterSet characters = Without(isNegated ? Without(All, members) : members, SetOf(left.Value, ignoresCase));
        return new WrittenAtom(BasicPartOf(isNegated, LeaveOutWhole(written.Groups["body"].Value), LeaveOutWhole(left.Value)), characters, !isNegated && !left.Success);
    }

    /// <summary>Writes a class without its characters past U+FFFF; empty when nothing is left that it matches.</summary>
    private static string BasicPartOf(bool isNegated, string body, string left)
    {
        if (body.Length == 0)
        {
            return isNegated ? AnyCharacter : string.Empty;
        }

        string leftOut = left.Length > 0 ? $"-[{left}]" : string.Empty;
        return isNegated ? $"[^{body}{leftOut}]" : $"[{body}{leftOut}]";
    }

    private static string LeaveOutWhole(string members) => Member.Replace(members, member => member.Groups["first"].Success ? string.Empty : member.Value);

    private static CharacterSet SetOf(string members, bool ignoresCase)
    {
        CharacterSet set = CharacterSet.Of(Member.Matches(members).SelectMany(member => SetOf(member, ignoresCase).Ranges));
        return ignoresCase ? Fold(set) : set;
    }

    private static CharacterSet SetOf(Match member, bool ignoresCase)
    {
        Group first = member.Groups["first"];
        if (first.Success)
        {
            Group last = member.Groups["last"];
            return CharacterSet.Of((CodeOf(first), CodeOf(last.Success ? last : first)));
        }

        if (member.Groups["perl"].Success)
        {
            return LeaveOutBasic(UnicodeSets.Perl(member.Groups["perl"].Value[0], isUnicode: true));
        }

        return member.Groups["sign"].Success ? PropertyOf(member, ignoresCase) : CharacterSet.Of();
    }

    /// <summary>
    /// What a property matches. As in ripgrep, its letters have all their forms before it is negated. .NET's names that are no category are those of
    /// blocks, such as <c>IsGreek</c>, all of them up to U+FFFF.
    /// </summary>
    private static CharacterSet PropertyOf(Match member, bool ignoresCase)
    {
        string name = member.Groups["property"].Value;
        CharacterSet set = name.StartsWith("Is", StringComparison.Ordinal) ? CharacterSet.Of() : LeaveOutBasic(UnicodeSets.Property(name, isNegated: false));
        CharacterSet folded = ignoresCase ? Fold(set) : set;
        return member.Groups["sign"].Value == "P" ? Without(All, folded) : folded;
    }

    private static int CodeOf(Group digits) => int.Parse(digits.ValueSpan, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);

    private static CharacterSet Fold(CharacterSet set) =>
        CharacterSet.Of([.. set.Ranges, .. Letters.Where(set.Contains).SelectMany(CaseFolding.FormsOf).Select(form => (form, form))]);

    private static CharacterSet LeaveOutBasic(CharacterSet set) =>
        CharacterSet.Of(set.Ranges.Where(range => range.Last >= First).Select(range => (Math.Max(range.First, First), range.Last)));

    private static CharacterSet Without(CharacterSet set, CharacterSet left) =>
        LeaveOutBasic(CharacterSet.Of([.. set.Complement(CharacterSet.LastCodePoint).Ranges, .. left.Ranges]).Complement(CharacterSet.LastCodePoint));
}
