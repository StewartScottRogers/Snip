using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Snip.DotNetRegex;

namespace Snip.RustRegex;

/// <summary>
/// Writes an expression that ignores case, wholly or in part, as one that heeds it: each letter becomes a class of all its forms
/// (<see cref="CaseFolding"/>), and each class gains the other forms of the letters in it. As in ripgrep, a class is folded before it is negated.
/// </summary>
public sealed class CaseFoldingRewriter
{
    /// <summary>All letters with other forms up to U+FFFF. Those past it are two characters each in an expression, and are not folded.</summary>
    private static readonly string BasicLetters = string.Concat(CaseFolding.Letters.Where(letter => letter <= char.MaxValue).Select(letter => (char)letter));

    private static readonly Lazy<string> AllCharacters = new(() => string.Concat(Enumerable.Range(0, char.MaxValue + 1).Select(code => (char)code)));

    /// <summary>What sets options: <c>(?i)</c>, or the start of a group such as <c>(?s-i:</c>.</summary>
    private static readonly Regex Flags = new(@"^\(\?(?<on>[imsx]*)(?:-(?<off>[imsx]*))?(?<end>[:)])$", RegexOptions.CultureInvariant);

    private static readonly Regex FoldsSomewhere = new(@"\(\?[msx]*i", RegexOptions.CultureInvariant);

    /// <summary>A negated property, or another escape, which is read so that its second character is not taken for the start of one.</summary>
    private static readonly Regex Escape = new(@"\\(?:P\{(?<name>[^}]*)\}|.)", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    /// <summary>The length of <c>\uD801\uDC00</c>, a character past U+FFFF.</summary>
    private const int PairLength = 12;

    private readonly Dictionary<string, string> written = new(StringComparer.Ordinal);

    private CaseFoldingRewriter()
    {
    }

    /// <summary>Rewrites an expression.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="options">Its options.</param>
    /// <returns>An expression to compile without <see cref="RegexOptions.IgnoreCase"/>.</returns>
    /// <param name="foldsPairs">
    /// Whether a letter past U+FFFF that stands outside a class, written as its two surrogates, is folded too. <c>snip find</c> asks for it; ripgrep has its
    /// own way with those letters.
    /// </param>
    public static string Rewrite(string expression, RegexOptions options, bool foldsPairs = false)
    {
        if (!options.HasFlag(RegexOptions.IgnoreCase) && !FoldsSomewhere.IsMatch(expression))
        {
            return expression;
        }

        CaseFoldingRewriter rewriter = new();
        StringBuilder output = new();
        IEnumerable<PatternToken> tokens = PatternAtomReader.ReadTokens(expression, options);
        foreach (PatternToken token in foldsPairs ? JoinPairs(tokens) : tokens)
        {
            output.Append(rewriter.Write(token));
        }

        return output.ToString();
    }

    private string Write(PatternToken token) => token switch
    {
        { Atom: null } => LeaveOutCaseFlag(token.Text),
        _ when token.Options.HasFlag(RegexOptions.IgnoreCase) => Fold(token.Text),
        _ => token.Text,
    };

    private static string LeaveOutCaseFlag(string text)
    {
        Match flags = Flags.Match(text);
        if (!flags.Success)
        {
            return text;
        }

        string on = flags.Groups["on"].Value.Replace("i", string.Empty, StringComparison.Ordinal);
        string off = flags.Groups["off"].Value.Replace("i", string.Empty, StringComparison.Ordinal);
        string end = flags.Groups["end"].Value;
        return (on + off).Length == 0 && end == ")" ? string.Empty : $"(?{on}{(off.Length > 0 ? "-" : string.Empty)}{off}{end}";
    }

    private string Fold(string atom)
    {
        if (!written.TryGetValue(atom, out string? folded))
        {
            folded = FoldAtom(atom);
            written.Add(atom, folded);
        }

        return folded;
    }

    private static string FoldAtom(string atom)
    {
        if (atom[0] == '[')
        {
            return FoldClass(ClassSubtraction.Written.Match(atom));
        }

        return atom.Length == PairLength && atom[1] == 'u' ? FoldPair(atom) : FoldOutsideClass(atom);
    }

    private static string FoldClass(Match read)
    {
        Group left = read.Groups["left"];
        return $"[{read.Groups["sign"].Value}{FoldMembers(read.Groups["body"].Value)}{(left.Success ? $"-[{FoldMembers(left.Value)}]" : string.Empty)}]";
    }

    private static string FoldOutsideClass(string atom)
    {
        if (atom.StartsWith("\\p{", StringComparison.Ordinal))
        {
            return $"[{FoldMembers(atom)}]";
        }

        if (atom.StartsWith("\\P{", StringComparison.Ordinal))
        {
            return $"[^{FoldMembers("\\p" + atom[2..])}]";
        }

        return CodeOf(atom) is int letter && CaseFolding.FormsOf(letter) is { Count: > 1 } forms ? $"[{Write(forms)}]" : atom;
    }

    /// <summary>Two atoms that are the halves of one character are given as one.</summary>
    private static List<PatternToken> JoinPairs(IEnumerable<PatternToken> tokens)
    {
        List<PatternToken> joined = [];
        foreach (PatternToken token in tokens)
        {
            if (joined.Count > 0 && AreHalves(joined[^1], token))
            {
                joined[^1] = joined[^1] with { Text = joined[^1].Text + token.Text };
            }
            else
            {
                joined.Add(token);
            }
        }

        return joined;
    }

    private static bool AreHalves(PatternToken first, PatternToken second) =>
        IsSurrogate(first, char.IsHighSurrogate) && IsSurrogate(second, char.IsLowSurrogate);

    private static bool IsSurrogate(PatternToken token, Func<char, bool> isHalf) =>
        token.Atom is not null && token.Text.Length == PairLength / 2 && token.Text.StartsWith("\\u", StringComparison.Ordinal) && isHalf((char)CodeOf(token.Text)!.Value);

    /// <summary>A letter past U+FFFF: all its forms have the same high surrogate, so they differ in the low one.</summary>
    private static string FoldPair(string atom)
    {
        char high = (char)CodeOf(atom[..(PairLength / 2)])!.Value;
        int letter = char.ConvertToUtf32(high, (char)CodeOf(atom[(PairLength / 2)..])!.Value);
        IEnumerable<char> lows = CaseFolding.FormsOf(letter).Select(form => char.ConvertFromUtf32(form)[1]);
        return $"{Write(high)}[{string.Concat(lows.Select(Write))}]";
    }

    /// <summary>The one character an atom is; null for an escape, such as <c>\w</c>, which holds all forms of its letters or none.</summary>
    private static int? CodeOf(string atom)
    {
        if (atom.Length == 1)
        {
            return atom[0];
        }

        return atom[1] == 'u' ? int.Parse(atom.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture) : null;
    }

    /// <summary>What stands in a class, with the other forms of its letters.</summary>
    private static string FoldMembers(string members)
    {
        string positive = Escape.Replace(members, escape => escape.Groups["name"].Success ? FoldNegatedProperty(escape) : escape.Value);
        return positive + OtherFormsOf(positive);
    }

    /// <summary>
    /// A negated property in a class, such as <c>\P{Lu}</c>, which holds no letter with a form that has the property. .NET has no short way to write it.
    /// </summary>
    private static string FoldNegatedProperty(Match property)
    {
        string positive = $"\\p{{{property.Groups["name"].Value}}}";
        string others = OtherFormsOf(positive);
        return others.Length == 0
            ? property.Value
            : string.Concat(Regex.Matches(AllCharacters.Value, $"[^{positive}{others}]+", RegexOptions.CultureInvariant).Select(run => $"{Write(run.Value[0])}-{Write(run.Value[^1])}"));
    }

    /// <summary>The forms of the letters that a class holds which it does not hold itself.</summary>
    private static string OtherFormsOf(string members)
    {
        HashSet<int> held = [.. Regex.Matches(BasicLetters, $"[{members}]", RegexOptions.CultureInvariant).Select(letter => (int)letter.Value[0])];
        return Write(held.SelectMany(CaseFolding.FormsOf).Where(form => !held.Contains(form)).Distinct().Order());
    }

    private static string Write(IEnumerable<int> letters) => string.Concat(letters.Select(letter => Write((char)letter)));

    private static string Write(char character) => string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:X4}");
}
