namespace Snip.Gdu.Scanner;

/// <summary>What one scan gave: the tree with gdu's warnings, or the error that stopped it.</summary>
public sealed class ScanOutcome
{
    internal ScanOutcome(DiskItem? root, string? error, IReadOnlyList<string> warnings)
    {
        Root = root;
        Error = error;
        Warnings = warnings;
    }

    /// <summary>
    /// Gets the scanned tree, or <see langword="null"/> when <see cref="Error"/> is set. One root is the tree's root
    /// (a file when the root is a file); several are children of a virtual top level with an empty name.
    /// </summary>
    public DiskItem? Root { get; }

    /// <summary>Gets gdu's error text (after <c>Error: </c>; gdu exits 1), or <see langword="null"/>.</summary>
    public string? Error { get; }

    /// <summary>Gets the lines gdu prints on stderr while it carries on (each unreadable directory, and under <c>--follow-symlinks</c> each broken link), in path order.</summary>
    public IReadOnlyList<string> Warnings { get; }
}
