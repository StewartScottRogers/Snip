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

    private readonly HashSet<DiskDirectory> _keptWhole = [];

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
            ImportedDiskUsageTotals.Compute(root, reader._keptWhole);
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
        return DecodeDirectory(items, null, WrittenByGdu(document[2]));
    }

    private DiskDirectory DecodeDirectory(List<object?> items, ImportedParent? parent, bool byGdu)
    {
        _ = items.Count > 0 ? items : throw new GoJsonException("directory array is empty");
        if (parent is null)
        {
            (Dictionary<string, object?> top, string topName) = ReadDirectoryEntry(items[0]);
            ImportedParent root = new(ImportedNames.TopPath(topName, _windows), ImportedNumbers.Unsigned(top, "dev") ?? 0);
            return DecodeEntries(items, top, root.Path, root, byGdu);
        }

        (Dictionary<string, object?> map, string name) = ReadNestedDirectoryEntry(items[0], parent);
        ImportedParent self = new(ImportedNames.Join(parent.Path, name, _windows), ImportedNumbers.Unsigned(map, "dev") ?? parent.Device);
        return DecodeEntries(items, map, name, self, byGdu);
    }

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
            throw new GoJsonException($"{parent.Path}: {failure.Message}", failure);
        }
    }

    private DiskDirectory DecodeEntries(List<object?> items, Dictionary<string, object?> map, string name, ImportedParent self, bool byGdu)
    {
        ImportedDirectoryStats stats = ImportedDirectoryStats.Read(map, byGdu);
        List<DiskItem> children = [.. items.Skip(1).Select(item => DecodeEntry(item, self, byGdu)).OfType<DiskItem>()];
        return BuildDirectory(name, self.Path, stats, children);
    }

    private DiskItem? DecodeEntry(object? item, ImportedParent parent, bool byGdu) => item switch
    {
        Dictionary<string, object?> file => ImportedFiles.Decode(file, parent, _windows),
        List<object?> directory => DecodeDirectory(directory, parent, byGdu),
        _ => null,
    };

    private DiskDirectory BuildDirectory(string name, string path, ImportedDirectoryStats stats, List<DiskItem> children)
    {
        long ownUsage = stats.OwnUsageInTotal ? Math.Max((stats.Usage ?? 0) - children.Sum(child => child.DiskUsage), 0) : stats.OwnUsage;
        DiskDirectory directory = new(name, new ScanEntry(name, path, ScanEntryKind.Directory, 0, ownUsage, stats.ModificationTime))
        {
            ApparentSize = stats.Size ?? 0,
            DiskUsage = stats.Usage ?? 0,
            ItemCount = stats.ItemCount ?? 0,
        };
        children.ForEach(directory.Add);
        if (stats.ReadError)
        {
            directory.MarkUnreadable("the export marks this directory as not read in full");
        }

        if (stats.KeepsTotals(children.Count, ownUsage))
        {
            _keptWhole.Add(directory);
        }

        return directory;
    }
}
