using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Loading;

/// <summary>What the UI has to show once a scan or an import is over.</summary>
/// <param name="Root">The tree, or <see langword="null"/> when there is none.</param>
/// <param name="ErrorText">The whole text of the error shown when there is none.</param>
public sealed record TreeLoadResult(DiskItem? Root, string? ErrorText)
{
    /// <summary>Gets a value indicating whether the tree is that of an earlier run's scan, read from the database (<c>--read-from-storage</c>).</summary>
    public bool IsOfEarlierRun { get; init; }
}
