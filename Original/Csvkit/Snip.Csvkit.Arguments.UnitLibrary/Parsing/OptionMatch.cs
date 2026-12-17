namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// One of argparse's option tuples: the action a command-line string names (<see langword="null"/>
/// for an unknown option), the option string it matched, and the separator and argument it carried.
/// </summary>
internal sealed record OptionMatch(ParserAction? Action, string OptionString, string? Separator, string? ExplicitArgument);
