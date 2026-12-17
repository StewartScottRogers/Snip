namespace Snip.Miller.Options;

/// <summary>A flag being parsed: the arguments, the flag's index among them, and where it writes.</summary>
/// <param name="Arguments">The arguments the flag is read from.</param>
/// <param name="Index">The index of the flag itself.</param>
/// <param name="Options">The options the flag sets.</param>
/// <param name="ReadFile">Reads a whole file, for <c>--files</c>.</param>
internal sealed record MillerFlagInput(
    IReadOnlyList<string> Arguments,
    int Index,
    MillerOptions Options,
    Func<string, MillerFileRead> ReadFile)
{
    /// <summary>Gets the flag as written.</summary>
    public string Flag => Arguments[Index];

    /// <summary>Gets a value indicating whether an argument follows the flag.</summary>
    public bool HasValue => Index + 1 < Arguments.Count;

    /// <summary>Gets the argument after the flag.</summary>
    public string Value => Arguments[Index + 1];
}
