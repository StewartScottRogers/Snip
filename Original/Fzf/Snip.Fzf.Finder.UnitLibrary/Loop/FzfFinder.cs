namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// fzf's interactive finder: shows the candidates that match the query as it is typed and prints the ones picked,
/// translated from fzf 0.76.0's <c>Run</c> and <c>Terminal.Loop</c> (<c>src/core.go</c>, <c>src/terminal.go</c>, MIT).
/// </summary>
public static class FzfFinder
{
    /// <summary>Runs the finder until something ends it, then prints the selection.</summary>
    /// <param name="request">The options, terminal, candidates and output.</param>
    /// <param name="cancellationToken">Ends the finder as an interrupt signal does: the terminal is restored, nothing is printed, exit code 130.</param>
    /// <returns>fzf's exit code: 0 accepted, 1 nothing matched, 130 aborted.</returns>
    /// <exception cref="IOException">The terminal or the output failed.</exception>
    public static async Task<int> RunAsync(FzfFinderRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        using FzfFinderSession session = new(request);
        return await new FzfFinderLoop(session).RunAsync(cancellationToken);
    }
}
