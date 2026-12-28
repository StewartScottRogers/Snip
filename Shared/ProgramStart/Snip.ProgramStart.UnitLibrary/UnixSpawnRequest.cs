using System.Runtime.InteropServices;

namespace Snip.ProgramStart;

/// <summary>
/// What <see cref="UnixSpawn"/> starts: the file, and apart from it the arguments the program sees, from its own name on. A text holds
/// a byte that is not UTF-8 as <see cref="UnixPaths.PathBytes"/> does, and the program gets that byte.
/// </summary>
/// <param name="Path">The program's file. No directory is searched for it.</param>
/// <param name="Arguments">Its arguments, the first of which it takes for its name.</param>
/// <param name="Environment">All its variables, each as <c>name=value</c>.</param>
public sealed record UnixSpawnRequest(string Path, IReadOnlyList<string> Arguments, IReadOnlyList<string> Environment)
{
    /// <summary>Gets what becomes its standard input, output and error, in that order; <see langword="null"/>, and one left out, is this process's own.</summary>
    public IReadOnlyList<SafeHandle?> Streams { get; init; } = [];

    /// <summary>Gets a value indicating whether all three streams are <c>/dev/null</c>, after <see cref="Streams"/>.</summary>
    public bool StreamsAreNullDevice { get; init; }

    /// <summary>Gets the directory it runs in, or <see langword="null"/> for this process's own.</summary>
    public string? WorkingDirectory { get; init; }

    /// <summary>Gets a value indicating whether it leads a new process group, whose ID is its own.</summary>
    public bool LeadsNewProcessGroup { get; init; }

    /// <summary>Gets a value indicating whether it starts with no signal blocked, and not with what the starting thread blocks.</summary>
    public bool BlocksNoSignal { get; init; }
}
