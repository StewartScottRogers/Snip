using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's regular-expression dialect, ported from <c>pkg/lib/regex.go</c>: a pattern written
/// <c>"..."</c> or <c>/.../</c> loses its delimiters, and <c>"..."i</c> or <c>/.../i</c> matches without
/// regard to case. Matches follow Go's <c>FindAll</c>: an empty match right where the previous match ended
/// does not count. A replacement's <c>\0</c> to <c>\9</c> stand for the match and its captures.
/// </summary>
internal static class MillerRegex
{
    private const int MaximumCompiledPatterns = 256;

    private static readonly ConcurrentDictionary<string, Regex> Compiled = new(StringComparer.Ordinal);

    private static readonly Regex CaptureReference = new(@"\\[0-9]", RegexOptions.CultureInvariant);

    private static readonly (string Start, string End, string Prefix)[] Delimiters =
    [
        ("\"", "\"", string.Empty),
        ("/", "/", string.Empty),
        ("\"", "\"i", "(?i)"),
        ("/", "/i", "(?i)"),
    ];

    /// <summary>Compiles <paramref name="pattern"/> as Miller's <c>CompileMillerRegex</c> does.</summary>
    /// <remarks>
    /// The pattern may come from anyone, so it runs without backtracking, in time linear in the text as Go's does
    /// (ADR-0259). Compiled patterns are kept, since a function gives its pattern again for every record.
    /// </remarks>
    /// <param name="pattern">The pattern, with any delimiters and case-insensitive suffix.</param>
    /// <returns>The regular expression.</returns>
    /// <exception cref="MillerRegexException">The pattern does not parse, or uses syntax Go does not have; mlr stops with this message.</exception>
    public static Regex Compile(string pattern)
    {
        if (Compiled.TryGetValue(pattern, out Regex? known))
        {
            return known;
        }

        Regex regex = Parse(pattern);
        if (Compiled.Count >= MaximumCompiledPatterns)
        {
            Compiled.Clear();
        }

        Compiled[pattern] = regex;
        return regex;
    }

    /// <summary>Gives the matches Go's <c>FindAllStringSubmatchIndex</c> gives.</summary>
    /// <param name="regex">The regular expression.</param>
    /// <param name="input">The text to search.</param>
    /// <returns>The matches, in order.</returns>
    public static IEnumerable<Match> GoMatches(Regex regex, string input)
    {
        int previousEnd = -1;
        for (Match match = regex.Match(input); match.Success; match = match.NextMatch())
        {
            if (match.Length > 0 || match.Index != previousEnd)
            {
                previousEnd = match.Index + match.Length;
                yield return match;
            }
        }
    }

    /// <summary>Replaces the first match, or every match, as Miller's <c>sub</c> and <c>gsub</c> do.</summary>
    /// <param name="input">The text.</param>
    /// <param name="pattern">The Miller pattern.</param>
    /// <param name="replacement">The replacement, where <c>\0</c> to <c>\9</c> stand for the match and its captures.</param>
    /// <param name="all">Whether to replace every match rather than the first.</param>
    /// <returns>The text with the replacements made.</returns>
    public static string Substitute(string input, string pattern, string replacement, bool all)
    {
        StringBuilder output = new();
        int end = 0;
        foreach (Match match in GoMatches(Compile(pattern), input))
        {
            output.Append(input, end, match.Index - end);
            output.Append(CaptureReference.Replace(replacement, reference => CaptureText(match, reference.Value[1] - '0')));
            end = match.Index + match.Length;
            if (!all)
            {
                break;
            }
        }

        return output.Append(input, end, input.Length - end).ToString();
    }

    private static Regex Parse(string pattern)
    {
        string body = StripDelimiters(pattern);
        try
        {
            return new Regex(body.Replace("(?P<", "(?<", StringComparison.Ordinal), RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        }
        catch (RegexParseException exception)
        {
            throw new MillerRegexException("mlr: error parsing regexp: " + DescribeError(pattern, exception), exception);
        }
        catch (NotSupportedException exception)
        {
            throw new MillerRegexException("mlr: error parsing regexp: " + (GoRefusedRegexSyntax.Describe(body) ?? exception.Message), exception);
        }
    }

    private static string CaptureText(Match match, int index) =>
        index < match.Groups.Count ? match.Groups[index].Value : string.Empty;

    /// <summary>Gives Go's description of a pattern error where snip maps it, else .NET's.</summary>
    private static string DescribeError(string pattern, RegexParseException exception) => exception.Error switch
    {
        RegexParseError.InsufficientClosingParentheses => $"missing closing ): `{pattern}`",
        RegexParseError.InsufficientOpeningParentheses => $"unexpected ): `{pattern}`",
        RegexParseError.UnterminatedBracket => $"missing closing ]: `{pattern[pattern.LastIndexOf('[')..]}`",
        _ => exception.Message,
    };

    private static string StripDelimiters(string pattern)
    {
        foreach ((string start, string end, string prefix) in Delimiters)
        {
            if (pattern.Length >= start.Length + end.Length && pattern.StartsWith(start, StringComparison.Ordinal) && pattern.EndsWith(end, StringComparison.Ordinal))
            {
                return prefix + pattern[start.Length..^end.Length];
            }
        }

        return pattern;
    }
}
