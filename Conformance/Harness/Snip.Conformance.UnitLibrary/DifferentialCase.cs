namespace Snip.Conformance;

/// <summary>One command line to run through Snip and through its upstream.</summary>
/// <param name="Subcommand">The words typed after <c>snip</c> that select the port, such as <c>find</c>; the upstream never sees them.</param>
/// <param name="Arguments">The arguments both programs are given.</param>
public sealed record DifferentialCase(IReadOnlyList<string> Subcommand, IReadOnlyList<string> Arguments)
{
    /// <summary>Gets the bytes both programs read from standard input.</summary>
    public ReadOnlyMemory<byte> StandardInput { get; init; }

    /// <summary>Gets the environment variables to set for both programs, or to remove where the value is null.</summary>
    public IReadOnlyDictionary<string, string?> Environment { get; init; } = new Dictionary<string, string?>();
}
