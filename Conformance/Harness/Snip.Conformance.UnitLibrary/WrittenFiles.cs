using System.Text;

namespace Snip.Conformance;

/// <summary>
/// Every file, folder and symbolic link below one directory, by relative path: the contents of the files, the
/// targets of the links, and no times. A link is never followed, so nothing outside the directory is read.
/// </summary>
internal sealed class WrittenFiles
{
    /// <summary>The most differing paths described; the rest are counted.</summary>
    public const int ShownPathLimit = 10;

    /// <summary>The most characters shown of one differing line of a file.</summary>
    public const int ShownLineLength = 200;

    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);

    private WrittenFiles()
    {
    }

    /// <summary>Gets the tree that holds nothing.</summary>
    public static WrittenFiles None { get; } = new();

    /// <summary>Reads the tree below a directory into memory.</summary>
    /// <param name="rootPath">The directory, which is not itself part of the result.</param>
    /// <returns>What the directory holds now.</returns>
    public static WrittenFiles ReadFrom(string rootPath)
    {
        WrittenFiles written = new();
        written.AddEntriesOf(new DirectoryInfo(rootPath), string.Empty);
        return written;
    }

    /// <summary>Describes how the tree Snip left differs from the tree the upstream left.</summary>
    /// <param name="upstream">The expected tree.</param>
    /// <param name="snip">The actual tree.</param>
    /// <returns>
    /// Empty when both hold the same paths with the same contents. Otherwise one part per differing path, in
    /// ordinal order, for at most <see cref="ShownPathLimit" /> paths; a file's part shows its bytes as
    /// <see cref="ProcessResultComparer.DescribeDifferences" /> does, each line cut at <see cref="ShownLineLength" />.
    /// </returns>
    public static string DescribeDifferences(WrittenFiles upstream, WrittenFiles snip)
    {
        List<string> parts = [.. upstream.entries.Keys
            .Union(snip.entries.Keys, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(path => DescribeDifference(
                ProcessResultComparer.Escape(Encoding.UTF8.GetBytes(path)),
                upstream.entries.GetValueOrDefault(path),
                snip.entries.GetValueOrDefault(path)))
            .Where(part => part.Length > 0)];
        string report = string.Concat(parts.Take(ShownPathLimit));
        return parts.Count > ShownPathLimit ? $"{report}... {parts.Count - ShownPathLimit} more paths differ\n" : report;
    }

    private static string DescribeDifference(string path, Entry? upstream, Entry? snip)
    {
        if (upstream is null)
        {
            return $"{snip!.Kind} {path}: only in snip's tree\n";
        }

        if (snip is null)
        {
            return $"{upstream.Kind} {path}: missing from snip's tree\n";
        }

        if (upstream.Kind != snip.Kind)
        {
            return $"{path}: a {upstream.Kind} in the upstream's tree, a {snip.Kind} in snip's\n";
        }

        StringBuilder report = new();
        ProcessResultComparer.AppendByteDifference(report, $"{upstream.Kind} {path}", upstream.Content, snip.Content, ShownLineLength);
        return report.ToString();
    }

    private void AddEntriesOf(DirectoryInfo folder, string pathPrefix)
    {
        foreach (FileSystemInfo entry in folder.EnumerateFileSystemInfos())
        {
            string path = pathPrefix + entry.Name;
            if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                // Any other kind of reparse point has no target, and throws here rather than pass uncompared.
                entries.Add(path, new Entry("link", Encoding.UTF8.GetBytes(entry.LinkTarget!)));
            }
            else if (entry is DirectoryInfo subfolder)
            {
                entries.Add(path, new Entry("folder", []));
                AddEntriesOf(subfolder, path + "/");
            }
            else
            {
                entries.Add(path, new Entry("file", File.ReadAllBytes(entry.FullName)));
            }
        }
    }

    /// <param name="Kind"><c>file</c>, <c>folder</c> or <c>link</c>, as a report names it.</param>
    /// <param name="Content">A file's bytes, a link's target as UTF-8, or nothing for a folder.</param>
    private sealed record Entry(string Kind, byte[] Content);
}
