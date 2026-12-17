namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>What <see cref="ExecutableResolver"/> found: the program to start, or ripgrep's error.</summary>
/// <param name="Program">The program to start; null when it was not found.</param>
/// <param name="Error">Ripgrep's error, such as <c>gzip: could not find executable in PATH</c>; null when it was found.</param>
public sealed record ExecutableResolution(string? Program, string? Error)
{
    /// <summary>A program that was found.</summary>
    /// <param name="program">The program to start.</param>
    /// <returns>The resolution.</returns>
    public static ExecutableResolution Found(string program) => new(program, null);

    /// <summary>A program that was not found.</summary>
    /// <param name="error">Ripgrep's error.</param>
    /// <returns>The resolution.</returns>
    public static ExecutableResolution NotFound(string error) => new(null, error);
}
