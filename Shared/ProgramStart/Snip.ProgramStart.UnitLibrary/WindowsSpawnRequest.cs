using System.Runtime.InteropServices;

namespace Snip.ProgramStart;

/// <summary>What <see cref="WindowsSpawn"/> starts: the file, and apart from it the command line, whose first word is the name the program sees.</summary>
/// <param name="Path">The file to start, with a directory. No directory is searched and no <c>.exe</c> is added.</param>
/// <param name="CommandLine">The command line, the program's name included (<see cref="WindowsSpawnTexts.CommandLineOf"/>).</param>
public sealed record WindowsSpawnRequest(string Path, string CommandLine)
{
    /// <summary>Gets the directory the program starts in; <see langword="null"/> for this process's own.</summary>
    public string? WorkingDirectory { get; init; }

    /// <summary>Gets the variables set for the program over this process's own.</summary>
    public IReadOnlyDictionary<string, string> AddedVariables { get; init; } = new Dictionary<string, string>();

    /// <summary>Gets whether the program leads a process group of its own, so that <c>CTRL_BREAK</c> can be sent to it and what it starts.</summary>
    public bool LeadsNewProcessGroup { get; init; }

    /// <summary>
    /// Gets the handles the program gets as standard input, output and error: for a stream that is not redirected and has none here
    /// (none given, or <see langword="null"/>), this process's own.
    /// </summary>
    public IReadOnlyList<SafeHandle?> Streams { get; init; } = [];

    /// <summary>Gets whether the program reads a pipe rather than this process's standard input.</summary>
    public bool RedirectsInput { get; init; }

    /// <summary>Gets whether the program writes its output to a pipe rather than to this process's.</summary>
    public bool RedirectsOutput { get; init; }

    /// <summary>Gets how many bytes the pipe the program writes its output to holds; 0 for the system's own, 4096.</summary>
    public int OutputPipeBytes { get; init; }

    /// <summary>Gets whether the program writes its errors to a pipe rather than to this process's.</summary>
    public bool RedirectsError { get; init; }
}
