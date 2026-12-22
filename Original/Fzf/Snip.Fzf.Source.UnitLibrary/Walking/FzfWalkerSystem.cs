using Snip.Walk;

namespace Snip.Fzf.Source.Walking;

/// <summary>What <see cref="FzfWalkerSource"/> asks of the machine, so that tests walk a scripted tree.</summary>
/// <param name="FileSystem">The disk walked.</param>
/// <param name="WorkingDirectory">The full path that relative roots start from.</param>
public sealed record FzfWalkerSystem(IWalkFileSystem FileSystem, string WorkingDirectory)
{
    /// <summary>
    /// Gets a value indicating whether fzf's Windows rules apply: a trailing separator of a root is kept, and a
    /// <c>--walker-skip</c> value is a path when it holds a backslash.
    /// </summary>
    public bool OnWindows { get; init; } = OperatingSystem.IsWindows();

    /// <summary>Gets a value indicating whether paths are listed with forward slashes on Windows, as fzf does when <c>MSYSTEM</c> is set.</summary>
    public bool UsesForwardSlashes { get; init; }

    /// <summary>Gets the question whether the link at a full path is a Windows junction, which fzf lists as a file and never enters.</summary>
    public Func<string, bool> IsJunction { get; init; } = _ => false;

    /// <summary>Gets the reader of what the link at a full path leads to in the end; its answer is <see langword="null"/> for anything but a link.</summary>
    public Func<string, FileSystemInfo?> ReadLinkTarget { get; init; } = path => Directory.ResolveLinkTarget(path, returnFinalTarget: true);

    /// <summary>The real disk, seen from this process.</summary>
    /// <param name="readEnvironmentVariable">Reads an environment variable; <c>MSYSTEM</c> is read.</param>
    /// <returns>The system.</returns>
    public static FzfWalkerSystem ForThisProcess(Func<string, string?> readEnvironmentVariable) =>
        ForThisProcess(readEnvironmentVariable, OperatingSystem.IsWindows());

    /// <summary>The real disk, seen from this process, with the rules of Windows or of other systems.</summary>
    internal static FzfWalkerSystem ForThisProcess(Func<string, string?> readEnvironmentVariable, bool onWindows)
    {
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        FzfWalkerSystem system = new(new DiskWalkFileSystem(), Environment.CurrentDirectory) { OnWindows = onWindows };
        return onWindows
            ? system with { UsesForwardSlashes = readEnvironmentVariable("MSYSTEM") is not null, IsJunction = WindowsJunction.IsAt }
            : system;
    }
}
