namespace Snip.Gdu.Scanner.Filters;

/// <summary>Scans Gdu.md's fixture t through a filter and writes the root's children as gdu's listing does, in bytes, largest first.</summary>
internal static class FixtureTListing
{
    /// <summary>Scans fixture t with the filter that <paramref name="filterFor"/> builds from the fixture's directory and the root's absolute path.</summary>
    public static async Task<(string Listing, string CountedFiles)> ScanAsync(Func<string, string, IScanFilter> filterFor)
    {
        string directory = FixtureT.Create();
        try
        {
            string root = Path.Join(directory, "t");
            DirectoryScanner scanner = new(new SystemScanFileSystem(windows: true), filterFor(directory, root), new ScanOptions { Sequential = true });
            ScanOutcome outcome = await scanner.ScanAsync([root], CancellationToken.None);
            DiskDirectory top = (DiskDirectory)outcome.Root!;
            string listing = string.Join(
                '\n',
                top.Children.OrderByDescending(child => child.ApparentSize).ThenByDescending(child => child.Name, StringComparer.Ordinal).Select(child => $"{child.ApparentSize} /{child.Name}"));
            List<string> files = [];
            CollectFiles(top, files);
            return (listing, string.Join(' ', files.Order(StringComparer.Ordinal)));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void CollectFiles(DiskDirectory directory, List<string> files)
    {
        foreach (DiskItem child in directory.Children)
        {
            if (child is DiskDirectory childDirectory)
            {
                CollectFiles(childDirectory, files);
            }
            else
            {
                files.Add(child.Name);
            }
        }
    }
}
