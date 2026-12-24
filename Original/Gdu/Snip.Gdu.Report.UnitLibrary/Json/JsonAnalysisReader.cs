using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>
/// Reads a gdu 6.0.0 JSON export (<c>-f</c>) back into a scanned tree, as gdu's analyze.ReadAnalysis and the totals
/// after it do, with its error messages. An export another program wrote (ncdu's) takes <c>asize</c> and
/// <c>dsize</c> as a directory's own sizes; one gdu wrote without totals takes them as its totals.
/// </summary>
public sealed class JsonAnalysisReader
{
    private readonly bool _windows;

    private JsonAnalysisReader(bool windows) => _windows = windows;

    /// <summary>Reads an export.</summary>
    /// <param name="json">The export's text.</param>
    /// <param name="windows">Whether paths join and names are checked as on Windows, where a backslash separates.</param>
    /// <returns>The rebuilt tree, or gdu's message after <c>Error: </c>.</returns>
    public static JsonImportOutcome Read(string json, bool windows)
    {
        ArgumentNullException.ThrowIfNull(json);
        JsonAnalysisReader reader = new(windows);
        try
        {
            DiskDirectory root = reader.DecodeDocument(GoJsonParser.Parse(json));
            ImportedDiskUsageTotals.Compute(root);
            return new JsonImportOutcome(root, null);
        }
        catch (GoJsonException failure)
        {
            return new JsonImportOutcome(null, "reading analysis: " + failure.Message);
        }
    }

    private static bool WrittenByGdu(object? header) =>
        header is not Dictionary<string, object?> map || map.GetValueOrDefault("progname") is not string program || program == "gdu";

    private static string DirectoryNameOf(Dictionary<string, object?> map) =>
        map.GetValueOrDefault("name") as string ?? throw new GoJsonException("directory name is not a string");

    private DiskDirectory DecodeDocument(object? data)
    {
        List<object?> document = data as List<object?> ?? throw new GoJsonException("JSON file does not contain top level array");
        _ = document.Count >= 4 ? document : throw new GoJsonException("top level array must have at least 4 items");
        List<object?> items = document[3] as List<object?> ?? throw new GoJsonException("array of maps not found in the top level array on 4th position");
        return DecodeTree(items, WrittenByGdu(document[2]));
    }

    // The directories still being read are kept on the heap, so a deep export cannot use up the stack.
    private DiskDirectory DecodeTree(List<object?> items, bool byGdu)
    {
        Stack<OpenDirectory> open = new([OpenTop(items, byGdu)]);
        while (true)
        {
            OpenDirectory directory = open.Peek();
            if (directory.Next < directory.Items.Count)
            {
                DecodeNext(open, directory, byGdu);
                continue;
            }

            DiskDirectory built = BuildDirectory(open.Pop(), isTop: open.Count == 0);
            if (!open.TryPeek(out OpenDirectory? holder))
            {
                return built;
            }

            holder.Children.Add(built);
        }
    }

    private void DecodeNext(Stack<OpenDirectory> open, OpenDirectory directory, bool byGdu)
    {
        switch (directory.Items[directory.Next++])
        {
            case Dictionary<string, object?> file:
                directory.Children.Add(ImportedFiles.Decode(file, directory.Self, _windows));
                break;
            case List<object?> child:
                open.Push(OpenBelow(child, directory.Self, byGdu));
                break;
        }
    }

    private OpenDirectory OpenTop(List<object?> items, bool byGdu)
    {
        (Dictionary<string, object?> map, string name) = ReadDirectoryEntry(FirstOf(items));
        ImportedParent self = new(ImportedNames.TopPath(name, _windows), ImportedNumbers.Unsigned(map, "dev") ?? 0, null);
        return new OpenDirectory(items, self, ImportedDirectoryStats.Read(map, byGdu));
    }

    private OpenDirectory OpenBelow(List<object?> items, ImportedParent parent, bool byGdu)
    {
        (Dictionary<string, object?> map, string name) = ReadNestedDirectoryEntry(FirstOf(items), parent);
        ImportedParent self = new(name, ImportedNumbers.Unsigned(map, "dev") ?? parent.Device, parent);
        return new OpenDirectory(items, self, ImportedDirectoryStats.Read(map, byGdu));
    }

    private static object? FirstOf(List<object?> items) => items.Count > 0 ? items[0] : throw new GoJsonException("directory array is empty");

    private static (Dictionary<string, object?> Map, string Name) ReadDirectoryEntry(object? entry)
    {
        Dictionary<string, object?> map = entry as Dictionary<string, object?> ?? throw new GoJsonException("directory item is not a map");
        return (map, DirectoryNameOf(map));
    }

    private (Dictionary<string, object?> Map, string Name) ReadNestedDirectoryEntry(object? entry, ImportedParent parent)
    {
        try
        {
            (Dictionary<string, object?> map, string name) = ReadDirectoryEntry(entry);
            return ImportedNames.IsPathElement(name, _windows) ? (map, name) : throw new GoJsonException($"invalid directory name {GoQuotedText.Quote(name)}");
        }
        catch (GoJsonException failure)
        {
            throw new GoJsonException($"{parent.PathWith(ImportedNames.Separator(_windows))}: {failure.Message}", failure);
        }
    }

    private DiskDirectory BuildDirectory(OpenDirectory read, bool isTop)
    {
        (string name, ImportedDirectoryStats stats, List<DiskItem> children) = (read.Self.Name, read.Stats, read.Children);
        long ownUsage = stats.OwnUsageInTotal ? Math.Max((stats.Usage ?? 0) - TotalUsage(children), 0) : stats.OwnUsage;
        DiskDirectory directory = new(name, new ScanEntry(name, name, ScanEntryKind.Directory, 0, ownUsage, stats.ModificationTime) { Device = read.Self.Device })
        {
            ParentPathSeparator = isTop ? null : ImportedNames.Separator(_windows),
            ApparentSize = stats.Size ?? 0,
            DiskUsage = stats.Usage ?? 0,
            ItemCount = stats.ItemCount ?? 0,
        };
        children.ForEach(directory.Add);
        if (stats.ReadError)
        {
            directory.MarkUnreadable("the export marks this directory as not read in full");
        }

        directory.KeepsTotals = stats.KeepsTotals(children.Count, ownUsage);

        return directory;
    }

    // Wraps around as gdu's int64 does: an export can hold any sizes.
    private static long TotalUsage(List<DiskItem> children) => children.Aggregate(0L, (total, child) => total + child.DiskUsage);

    /// <summary>A directory whose entries are not all read yet; the first of its items is its own entry.</summary>
    private sealed class OpenDirectory(List<object?> items, ImportedParent self, ImportedDirectoryStats stats)
    {
        public List<object?> Items => items;

        public ImportedParent Self => self;

        public ImportedDirectoryStats Stats => stats;

        public List<DiskItem> Children { get; } = [];

        public int Next { get; set; } = 1;
    }
}
