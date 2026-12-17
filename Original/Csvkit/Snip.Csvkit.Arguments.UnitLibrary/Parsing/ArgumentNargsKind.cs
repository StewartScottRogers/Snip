namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>How many command-line strings an argument takes: argparse's <c>nargs=</c>.</summary>
public enum ArgumentNargsKind
{
    /// <summary>No <c>nargs</c>: exactly one string, kept as a single value.</summary>
    Single,

    /// <summary><c>'?'</c>: zero or one string.</summary>
    Optional,

    /// <summary><c>'*'</c>: any number of strings, kept as a list.</summary>
    ZeroOrMore,

    /// <summary><c>'+'</c>: one or more strings, kept as a list.</summary>
    OneOrMore,

    /// <summary>An integer <c>nargs</c>: exactly that many strings, kept as a list.</summary>
    Exactly,
}
