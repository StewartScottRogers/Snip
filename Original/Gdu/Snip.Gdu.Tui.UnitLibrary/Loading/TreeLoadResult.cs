using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Loading;

/// <summary>What the UI has to show once a scan or an import is over.</summary>
/// <param name="Root">The tree, or <see langword="null"/> when there is none.</param>
/// <param name="ErrorText">The whole text of the error shown when there is none.</param>
public sealed record TreeLoadResult(DiskItem? Root, string? ErrorText);
