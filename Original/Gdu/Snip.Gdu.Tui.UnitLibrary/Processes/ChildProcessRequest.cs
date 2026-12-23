namespace Snip.Gdu.Tui.Processes;

/// <summary>A program to start. Its arguments reach it as they are: no shell reads them.</summary>
/// <param name="Program">A path, or a name looked up in <c>PATH</c>.</param>
/// <param name="Arguments">The arguments.</param>
public sealed record ChildProcessRequest(string Program, params IReadOnlyList<string> Arguments)
{
    /// <summary>Gets the environment variables it gets besides this process's.</summary>
    public IReadOnlyDictionary<string, string> Variables { get; init; } = new Dictionary<string, string>();

    /// <summary>Gets what <see cref="IChildProcesses.Run"/> sends to its standard input.</summary>
    public string Input { get; init; } = string.Empty;
}
