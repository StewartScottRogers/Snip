namespace Snip.Gdu.Scanner.Filters;

/// <summary>gdu's <c>--no-hidden</c> (<c>-H</c>): leaves out every directory whose name starts with a dot; files are kept.</summary>
public sealed class HiddenDirectoryFilter : IScanFilter
{
    /// <summary>Gets the one instance.</summary>
    public static HiddenDirectoryFilter Instance { get; } = new();

    /// <inheritdoc/>
    public bool IncludesDirectory(ScanEntry directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        return !directory.Name.StartsWith('.');
    }

    /// <inheritdoc/>
    public bool IncludesFile(ScanEntry file) => true;
}
