using System.Text.RegularExpressions;
using Snip.Ripgrep.Matcher.Pcre2.Backtracking;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>The .NET expressions of one <c>-P</c> pattern, each compiled when a text first needs it (ADR-0034).</summary>
internal sealed class Pcre2Expressions
{
    // By what the texts hold, as the number of a TextKinds.
    private readonly Lazy<TextPattern>[] compiled;

    /// <summary>Reads the patterns.</summary>
    /// <param name="joined">All of them as one, as ripgrep joins them.</param>
    /// <param name="options">The search options.</param>
    /// <exception cref="RipgrepPatternException">PCRE2 refuses the pattern, or it needs what snip search does not have.</exception>
    public Pcre2Expressions(string joined, MatcherOptions options)
    {
        string wrapped = Wrap(joined, options);
        Pcre2Pattern pattern = Pcre2Pattern.Read(wrapped, FlagsOf(joined, options));
        if (pattern.NeedsBacktracking)
        {
            compiled = Backtracking(Pcre2ProgramCompiler.Compile(pattern, wrapped, !options.NoUnicode), options);
            return;
        }

        BackReferenceText? backReferences = options.NoUnicode ? null : BackReferenceText.For(pattern);
        compiled = [.. Enumerable.Range(0, 4).Select(kinds => new Lazy<TextPattern>(() =>
            new TextPattern(new CompiledPattern(Pcre2ExpressionWriter.Write(pattern, (TextKinds)kinds), RegexOptions.CultureInvariant, options, pattern.GroupNumbers, backReferences, matchStartGroup: pattern.MatchStartGroup))))];
        _ = compiled[(int)TextKinds.Basic].Value;
    }

    // Only whether a text has bytes that are not UTF-8 changes how it is matched; a character past U+FFFF is one character already.
    private static Lazy<TextPattern>[] Backtracking(Pcre2Program program, MatcherOptions options) =>
        [.. Enumerable.Range(0, 4).Select(kinds => new Lazy<TextPattern>(() =>
            new TextPattern(new Pcre2BacktrackingPattern(program, options, ((TextKinds)kinds).HasFlag(TextKinds.Invalid)))))];

    /// <summary>The expression for a text.</summary>
    /// <param name="text">The text.</param>
    public TextPattern For(SearchedText text) => compiled[(int)(
        (text.HasSupplementary ? TextKinds.Supplementary : TextKinds.Basic) | (text.HasInvalidBytes ? TextKinds.Invalid : TextKinds.Basic))].Value;

    /// <summary>Whether there is an uppercase letter, with which <c>-S</c> heeds case. As in ripgrep, a character straight after a backslash is not looked at.</summary>
    private static bool HasUppercase(string joined)
    {
        for (int index = 0; index < joined.Length; index++)
        {
            if (CaseFolding.IsUppercaseAt(joined, index))
            {
                return true;
            }

            index += joined[index] == '\\' ? 1 : 0;
        }

        return false;
    }

    /// <summary>Puts around the patterns what ripgrep puts there for <c>-x</c>, which wins, or for <c>-w</c>. Offsets of faults count it.</summary>
    private static string Wrap(string joined, MatcherOptions options) => options switch
    {
        { LineRegexp: true } => $"(?m:^)(?:{joined})(?m:$)",
        { WordRegexp: true } => $"(?<!\\w)(?:{joined})(?!\\w)",
        _ => joined,
    };

    private static Pcre2Flags FlagsOf(string joined, MatcherOptions options) => new(
        IgnoresCase: options.Case == CaseMode.Insensitive || (options.Case == CaseMode.Smart && !HasUppercase(joined)),
        IsMultiline: true,
        IsDotAll: options is { Multiline: true, MultilineDotAll: true },
        IsExtended: false,
        IsExtendedInClass: false,
        CapturesNamedOnly: false,
        IsUngreedy: false,
        IsUnicode: !options.NoUnicode,
        EndsLinesWithCarriageReturn: options.LineTerminator == LineTerminator.CarriageReturnLineFeed);
}
