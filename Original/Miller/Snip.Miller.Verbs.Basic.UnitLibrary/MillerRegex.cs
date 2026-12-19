using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// Miller's regular expressions for verbs (<c>lib/regex.go</c>): <c>CompileMillerRegex</c>, which
/// strips <c>"..."</c> or <c>/.../</c> and takes a trailing <c>i</c> as case-insensitive; the
/// first-match replacement with <c>\0</c> to <c>\9</c> captures that <c>rename -r</c> does; and Go's
/// <c>ReplaceAllString</c>, with <c>$1</c> and <c>${name}</c> captures, that <c>rename -g</c> does.
/// </summary>
internal static class MillerRegex
{
    private static readonly Regex TemplateName = new(@"\G\$(?:\{(?<braced>[A-Za-z0-9_]+)\}|(?<bare>[A-Za-z0-9_]+))", RegexOptions.CultureInvariant);

    private static readonly Regex CaptureReference = new(@"\\[0-9]", RegexOptions.CultureInvariant);

    /// <summary>Compiles a Miller regex.</summary>
    /// <param name="text">The regex as given on the command line.</param>
    /// <returns>The compiled regex.</returns>
    /// <exception cref="ArgumentException">The regex does not compile; the message is Go's <c>regexp</c> error, such as <c>error parsing regexp: missing closing ): `(`</c>.</exception>
    public static Regex Compile(string text)
    {
        string pattern = Unwrap(text);
        if (pattern.Contains("(?=", StringComparison.Ordinal) || pattern.Contains("(?!", StringComparison.Ordinal))
        {
            string syntax = pattern.Contains("(?=", StringComparison.Ordinal) ? "(?=" : "(?!";
            throw new ArgumentException($"error parsing regexp: invalid or unsupported Perl syntax: `{syntax}`");
        }

        try
        {
            return new Regex(pattern, RegexOptions.CultureInvariant);
        }
        catch (RegexParseException exception)
        {
            throw new ArgumentException("error parsing regexp: " + GoErrorText(exception, pattern), exception);
        }
    }

    /// <summary>Replaces the first match, interpolating <c>\0</c> to <c>\9</c> in the replacement (Miller's <c>RegexCompiledSub</c>).</summary>
    public static string ReplaceFirst(string input, Regex regex, string replacement)
    {
        Match match = regex.Match(input);
        if (!match.Success)
        {
            return input;
        }

        string interpolated = CaptureReference.Replace(replacement, reference => GroupText(match, reference.Value[1] - '0'));
        return input[..match.Index] + interpolated + input[(match.Index + match.Length)..];
    }

    /// <summary>Replaces every match as Go's <c>ReplaceAllString</c> does: an empty match where the last match ended is skipped, and <c>$name</c> is expanded.</summary>
    public static string ReplaceAll(string input, Regex regex, string template)
    {
        StringBuilder result = new();
        int copied = 0;
        int lastEnd = -1;
        foreach (Match match in regex.Matches(input))
        {
            if (match.Length == 0 && match.Index == lastEnd)
            {
                continue;
            }

            result.Append(input, copied, match.Index - copied).Append(Expand(template, match));
            copied = match.Index + match.Length;
            lastEnd = copied;
        }

        return result.Append(input, copied, input.Length - copied).ToString();
    }

    private static string Unwrap(string text) =>
        text.Length < 2 || (text[0] != '"' && text[0] != '/') ? text : UnwrapDelimited(text, text[0]);

    private static string UnwrapDelimited(string text, char delimiter)
    {
        if (text[^1] == delimiter)
        {
            return text[1..^1];
        }

        bool caseInsensitive = text.Length > 2 && text.EndsWith(delimiter + "i", StringComparison.Ordinal);
        return caseInsensitive ? "(?i)" + text[1..^2] : text;
    }

    private static string GoErrorText(RegexParseException exception, string pattern) => exception.Error switch
    {
        RegexParseError.InsufficientClosingParentheses => $"missing closing ): `{pattern}`",
        RegexParseError.InsufficientOpeningParentheses => $"unexpected ): `{pattern}`",
        RegexParseError.UnterminatedBracket => $"missing closing ]: `{pattern[pattern.LastIndexOf('[')..]}`",
        _ => GoOperatorErrorText(exception, pattern),
    };

    private static string GoOperatorErrorText(RegexParseException exception, string pattern) => exception.Error switch
    {
        RegexParseError.NestedQuantifiersNotParenthesized => $"invalid nested repetition operator: `{pattern.Substring(exception.Offset - 2, 2)}`",
        RegexParseError.QuantifierAfterNothing => $"missing argument to repetition operator: `{pattern[exception.Offset - 1]}`",
        RegexParseError.UnescapedEndingBackslash => "trailing backslash at end of expression: ``",
        _ => exception.Message,
    };

    private static string GroupText(Match match, int number) => match.Groups[number].Value;

    private static string Expand(string template, Match match)
    {
        StringBuilder expanded = new();
        int at = 0;
        while (at < template.Length)
        {
            int dollar = template.IndexOf('$', at);
            if (dollar < 0)
            {
                break;
            }

            expanded.Append(template, at, dollar - at);
            at = ExpandOne(template, dollar, match, expanded);
        }

        return expanded.Append(template, at, template.Length - at).ToString();
    }

    private static int ExpandOne(string template, int dollar, Match match, StringBuilder expanded)
    {
        if (dollar + 1 < template.Length && template[dollar + 1] == '$')
        {
            expanded.Append('$');
            return dollar + 2;
        }

        Match name = TemplateName.Match(template, dollar);
        if (!name.Success)
        {
            expanded.Append('$');
            return dollar + 1;
        }

        string groupName = name.Groups["braced"].Success ? name.Groups["braced"].Value : name.Groups["bare"].Value;
        expanded.Append(match.Groups[groupName].Value);
        return dollar + name.Length;
    }
}
