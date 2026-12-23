namespace Snip.Gdu.Options;

/// <summary>What pflag knows after parsing a command line, without the values: which flags were set and which words are arguments.</summary>
/// <param name="SetFlags">The long names of the flags the command line set, whatever the value.</param>
/// <param name="Arguments">The words that are not flags or their values, in order.</param>
/// <param name="EndedByTerminator">Whether a <c>--</c> ended the flags.</param>
/// <param name="Error">pflag's message for the first bad flag, else null.</param>
public sealed record GduParsedFlags(
    IReadOnlyCollection<string> SetFlags,
    IReadOnlyList<string> Arguments,
    bool EndedByTerminator,
    string? Error);
