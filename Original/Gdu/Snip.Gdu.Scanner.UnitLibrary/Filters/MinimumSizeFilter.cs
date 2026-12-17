namespace Snip.Gdu.Scanner.Filters;

/// <summary>gdu's <c>--min-size</c>: leaves out files whose apparent size is below the minimum, and, when the minimum is above 0, every directory below a root left without a kept file.</summary>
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

    /// <inheritdoc/>
    public bool FiltersFiles => minimumSize > 0;

    /// <inheritdoc/>
    public bool HidesDirectoriesWithoutFiles => minimumSize > 0;
}
