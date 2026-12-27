namespace Snip.Gdu.Tui.Processes;

/// <summary>A program to start. Its arguments reach it as they are: no shell reads them.</summary>
/// <param name="Program">A path, or a name looked up in <c>PATH</c>.</param>
/// <param name="Arguments">The arguments.</param>
public sealed record ChildProcessRequest(string Program, params IReadOnlyList<string> Arguments)
{
    /// <summary>Gets the environment variables it gets besides this process's.</summary>
    public IReadOnlyDictionary<string, string> Variables { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets what <see cref="IChildProcesses.Run"/> sends to its standard input: the bytes a path's text stands for
    /// (<see cref="Snip.UnixPaths.PathBytes"/>), which for any other text are its UTF-8.
    /// </summary>
    public string Input { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether <see cref="IChildProcesses.Run"/> throws its output away and waits for the program alone.
    /// A clipboard program such as <c>xclip</c> leaves a process behind that holds the output open for as long as it runs.
    /// </summary>
    public bool DiscardsOutput { get; init; }
}
