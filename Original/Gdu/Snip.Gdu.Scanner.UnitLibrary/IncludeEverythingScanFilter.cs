namespace Snip.Gdu.Scanner;

/// <summary>The filter gdu uses when no filter option is given: every entry is kept.</summary>
public sealed class IncludeEverythingScanFilter : IScanFilter
{
    /// <summary>Gets the one instance.</summary>
    public static IncludeEverythingScanFilter Instance { get; } = new();

    /// <inheritdoc/>
    public bool IncludesDirectory(ScanEntry directory) => true;

    /// <inheritdoc/>
    public bool IncludesFile(ScanEntry file) => true;
}
