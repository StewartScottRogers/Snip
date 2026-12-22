namespace Snip.Conformance.Ripgrep;

/// <summary>One command line given to both rg and <c>snip search</c>.</summary>
/// <param name="Arguments">The arguments after <c>rg</c> or <c>snip search</c>.</param>
internal sealed record RipgrepRun(params string[] Arguments)
{
    /// <summary>
    /// Gets the text both programs read from a pipe, as UTF-8; null gives them the null device. The difference shows
    /// without a path: ripgrep searches a pipe, even an empty one, but with the null device the working directory.
    /// </summary>
    public string? StandardInput { get; init; }

    /// <summary>Gets the environment variables set for both programs.</summary>
    public IReadOnlyDictionary<string, string> Environment { get; init; } = new Dictionary<string, string>();

    /// <inheritdoc/>
    public override string ToString() => string.Join(' ', Arguments);
}
