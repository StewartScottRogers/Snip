namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>An argument's <c>nargs=</c>: its kind, and the count when the kind is <see cref="ArgumentNargsKind.Exactly"/>.</summary>
/// <param name="Kind">The kind of <c>nargs</c>.</param>
/// <param name="Count">The number of strings for <see cref="ArgumentNargsKind.Exactly"/>; 0 otherwise.</param>
public readonly record struct ArgumentNargs(ArgumentNargsKind Kind, int Count)
{
    /// <summary>No <c>nargs</c>: one string.</summary>
    public static ArgumentNargs Single => new(ArgumentNargsKind.Single, 0);

    /// <summary><c>nargs='?'</c>.</summary>
    public static ArgumentNargs Optional => new(ArgumentNargsKind.Optional, 0);

    /// <summary><c>nargs='*'</c>.</summary>
    public static ArgumentNargs ZeroOrMore => new(ArgumentNargsKind.ZeroOrMore, 0);

    /// <summary><c>nargs='+'</c>.</summary>
    public static ArgumentNargs OneOrMore => new(ArgumentNargsKind.OneOrMore, 0);

    /// <summary><c>nargs=<paramref name="count"/></c>.</summary>
    /// <param name="count">How many strings the argument takes.</param>
    /// <returns>The <c>nargs</c>.</returns>
    public static ArgumentNargs Exactly(int count) => new(ArgumentNargsKind.Exactly, count);
}
