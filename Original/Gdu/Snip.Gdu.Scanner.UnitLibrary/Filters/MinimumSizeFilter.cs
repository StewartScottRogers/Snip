namespace Snip.Gdu.Scanner.Filters;

/// <summary>gdu's <c>--min-size</c>: leaves out files whose apparent size is below the minimum; directories are kept.</summary>
/// <param name="minimumSize">The smallest apparent size kept, in bytes; 0 or less keeps every file.</param>
public sealed class MinimumSizeFilter(long minimumSize) : IScanFilter
{
    /// <inheritdoc/>
    public bool IncludesDirectory(ScanEntry directory) => true;

    /// <inheritdoc/>
    public bool IncludesFile(ScanEntry file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return file.ApparentSize >= minimumSize;
    }
}
