namespace Snip.Jq.Options;

/// <summary>One of jq-1.8.2's options: its short letter (or none), its long name and what reading it does.</summary>
/// <param name="ShortName">The letter after <c>-</c>, or <see langword="null"/> for a long-only option.</param>
/// <param name="LongName">The name after <c>--</c>.</param>
/// <param name="Apply">Reads the option (and any parameters after it); returns a result when the command line is done with, or <see langword="null"/> to read on.</param>
internal sealed record JqOption(char? ShortName, string LongName, Func<JqParseState, JqParseResult?> Apply);
