using System.Buffers;
using System.Text.RegularExpressions;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>
/// Which styles can hold a text, as <c>yaml_emitter_analyze_scalar</c> of mlr's YAML library decides (<c>emitterc.go</c> of
/// <c>go.yaml.in/yaml/v3</c> 3.0.6, MIT licence). Only the rules for block collections are kept: mlr writes a flow
/// collection only when it is empty.
/// </summary>
/// <param name="IsMultiline">Whether the text has a line break.</param>
/// <param name="AllowsPlain">Whether the text can stand as it is.</param>
/// <param name="AllowsSingleQuoted">Whether the text can stand in single quotes.</param>
/// <param name="AllowsLiteral">Whether the text can stand in a <c>|</c> block.</param>
internal readonly record struct YamlTextShape(bool IsMultiline, bool AllowsPlain, bool AllowsSingleQuoted, bool AllowsLiteral)
{
    // The line breaks that need no escape; a text with one of the others allows double quotes only.
    private const string PrintableBreaks = "\n\u2028\u2029";

    // What makes a plain text read as YAML's own punctuation: a document marker, an indicator at the start, a key's colon, a comment.
    private static readonly Regex Indicators = new(
        """\A(?:---|\.\.\.|[#,\[\]{}&*!|>'"%@`]|[?:-](?:[ \t]|\z))|:(?:[ \t]|\z)|(?<=[ \t\n\u2028\u2029])#""",
        RegexOptions.CultureInvariant);

    private static readonly SearchValues<string> BreakThenSpace = SearchValues.Create(["\n ", "\u2028 ", "\u2029 "], StringComparison.Ordinal);

    private static readonly SearchValues<string> SpaceThenBreak = SearchValues.Create([" \n", " \u2028", " \u2029"], StringComparison.Ordinal);

    /// <summary>Finds the shape of a text.</summary>
    /// <param name="text">The text, not empty.</param>
    /// <returns>The shape.</returns>
    public static YamlTextShape Of(string text)
    {
        if (text.Any(NeedsEscape))
        {
            return new YamlTextShape(text.Any(YamlCharacters.IsBreak), AllowsPlain: false, AllowsSingleQuoted: false, AllowsLiteral: false);
        }

        bool isMultiline = text.AsSpan().ContainsAny(PrintableBreaks);
        bool hasSpaceThenBreak = text.AsSpan().ContainsAny(SpaceThenBreak);
        bool allowsSingleQuoted = !hasSpaceThenBreak && !HasTabOrBreakThenSpace(text);
        return new YamlTextShape(
            isMultiline,
            AllowsPlain: allowsSingleQuoted && !isMultiline && !HasOuterSpaceOrIndicator(text),
            allowsSingleQuoted,
            AllowsLiteral: !hasSpaceThenBreak && text[^1] != ' ');
    }

    private static bool NeedsEscape(char character) => character != '\t' && !YamlCharacters.IsPrintable(character);

    private static bool HasTabOrBreakThenSpace(string text) => text.Contains('\t', StringComparison.Ordinal) || text.AsSpan().ContainsAny(BreakThenSpace);

    private static bool HasOuterSpaceOrIndicator(string text) => text[0] == ' ' || text[^1] == ' ' || Indicators.IsMatch(text);
}
