using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>Reads an imported file entry as gdu's decodeDir does: its name, sizes (<c>shsize</c> among them), time, <c>notreg</c>, <c>ino</c> and <c>hlnkc</c>.</summary>
internal static class ImportedFiles
{
    public static DiskFile Decode(Dictionary<string, object?> map, ImportedParent parent, bool windows)
    {
        string name = map.GetValueOrDefault("name") as string ?? throw new GoJsonException("file name is not a string");
        _ = ImportedNames.IsPathElement(name, windows) ? name : throw new GoJsonException($"{parent.PathWith(ImportedNames.Separator(windows))}: invalid file name {GoQuotedText.Quote(name)}");
        bool notRegular = map.GetValueOrDefault("notreg") is true;
        return new DiskFile(name, EntryOf(map, name, parent.Device, notRegular))
        {
            Flag = FlagOf(map, notRegular),
            ParentPathSeparator = ImportedNames.Separator(windows),
            SharedUsage = ImportedNumbers.Integer(map, "shsize") ?? 0,
        };
    }

    private static char FlagOf(Dictionary<string, object?> map, bool notRegular)
    {
        if (map.GetValueOrDefault("hlnkc") is true)
        {
            return DiskItemFlag.HardLink;
        }

        return notRegular ? DiskItemFlag.NotRegular : DiskItemFlag.None;
    }

    private static ScanEntry EntryOf(Dictionary<string, object?> map, string name, ulong device, bool notRegular)
    {
        ulong inode = ImportedNumbers.Unsigned(map, "ino") ?? 0;
        return new ScanEntry(
            name,
            name,
            notRegular ? ScanEntryKind.Other : ScanEntryKind.RegularFile,
            ImportedNumbers.Integer(map, "asize") ?? 0,
            ImportedNumbers.Integer(map, "dsize") ?? 0,
            ImportedNumbers.ModificationTime(map))
        {
            Device = device,
            Inode = inode == 0 ? null : inode,
            LinkCount = inode == 0 ? 1 : 2,
        };
    }
}
