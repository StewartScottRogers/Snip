namespace Snip.Gdu.Scanner.Filters;

/// <summary>Keeps an entry only when every one of its filters keeps it, as gdu combines its filter options.</summary>
/// <param name="filters">The filters, every one of which must keep an entry.</param>
public sealed class AllOfScanFilter(IReadOnlyList<IScanFilter> filters) : IScanFilter
{
    /// <inheritdoc/>
    public bool IncludesDirectory(ScanEntry directory) => filters.All(filter => filter.IncludesDirectory(directory));

    /// <inheritdoc/>
    public bool IncludesFile(ScanEntry file) => filters.All(filter => filter.IncludesFile(file));

    /// <inheritdoc/>
    public bool MayIncludeByName(ScanEntry file) => filters.All(filter => filter.MayIncludeByName(file));

    /// <inheritdoc/>
    public bool FiltersFiles => filters.Any(filter => filter.FiltersFiles);

    /// <inheritdoc/>
    public bool HidesDirectoriesWithoutFiles => filters.Any(filter => filter.HidesDirectoriesWithoutFiles);
}
