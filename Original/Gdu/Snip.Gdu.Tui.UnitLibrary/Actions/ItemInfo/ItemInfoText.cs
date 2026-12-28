using System.Globalization;
using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.ItemInfo;

/// <summary>
/// What gdu's "Item info" box says about one item. Names, paths and link targets go through
/// <see cref="StyledText.Append(string, CellStyle)"/> alone, which leaves out control characters and reads no colour tags.
/// </summary>
/// <param name="BoxRows">The box's height, its border and space included.</param>
/// <param name="Lines">The text's lines, not yet wrapped.</param>
internal sealed record ItemInfoText(int BoxRows, IReadOnlyList<StyledText> Lines)
{
    private const int RowsOfEveryItem = 12;

    // gdu indents a linked file's path with a tab, which tview draws as four spaces.
    private const string LinkIndent = "    ";

    /// <summary>Says what gdu says about an item.</summary>
    /// <param name="session">The UI that lists it.</param>
    /// <param name="item">The item.</param>
    public static ItemInfoText Of(TuiSession session, DiskItem item)
    {
        CellStyle text = session.Theme.BoxText;
        int rows = RowsOfEveryItem;
        List<StyledText> lines =
        [
            Field(text, "Name:", NameOf(session, item)),
            Field(text, "Path:", item.FullPath),
            Field(text, "Type:", TypeOf(item)),
        ];
        string target = TargetToShow(session, item);
        if (target.Length > 0)
        {
            lines.Add(Field(text, "Target:", target));
            rows++;
        }

        lines.Add(new StyledText());
        lines.Add(SizeLine(session, "   ", "Disk usage:", item.DiskUsage));
        lines.Add(SizeLine(session, string.Empty, "Apparent size:", item.ApparentSize));
        IReadOnlyList<DiskFile> links = HardLinksOf(session.Browser.Top!, item);
        if (links.Count > 0)
        {
            // gdu never turns the bold of the sizes off again.
            CellStyle bold = text with { IsBold = true };
            lines.Add(new StyledText());
            lines.Add(new StyledText().Append("Hard-linked files:", bold));
            lines.AddRange(links.Select(file => new StyledText().Append(LinkIndent + file.FullPath, bold)));
            rows += 2 + links.Count;
        }

        return new ItemInfoText(rows, lines);
    }

    // A scanned root is named by its path in the tree, and here, as in gdu, by its base name.
    private static string NameOf(TuiSession session, DiskItem item) => item.Parent is null || DiskItemOrder.IsVirtualTop(item.Parent)
        ? new DiskItemOrder(session.Options.DirectorySeparator).BaseName(item)
        : item.Name;

    // Only a symbolic link has one, and only --show-symlink-target shows it.
    private static string TargetToShow(TuiSession session, DiskItem item) =>
        session.Options.ShowSymlinkTarget && item is DiskFile file ? file.SymlinkTarget : string.Empty;

    private static string TypeOf(DiskItem item) => item is DiskFile file ? TypeOfFile(file) : TypeOfDirectory(item);

    private static string TypeOfDirectory(DiskItem directory) => directory.Flag switch
    {
        DiskItemFlag.Zip => "ZipDirectory",
        DiskItemFlag.Tar => "TarDirectory",
        _ => "Directory",
    };

    private static string TypeOfFile(DiskFile file) => file.Parent?.Flag switch
    {
        DiskItemFlag.Zip => "ZipFile",
        DiskItemFlag.Tar => "TarFile",
        _ => file.Flag == DiskItemFlag.NotRegular ? TypeOfIrregularFile(file) : "File",
    };

    private static string TypeOfIrregularFile(DiskFile file) => file.SymlinkTarget.Length > 0 ? "Symlink" : "Other";

    private static StyledText Field(CellStyle text, string label, string value) =>
        new TaggedText(text).AppendTagged(TuiTheme.BoldTag).Append(label).AppendTagged("[::-]").Append(" " + value).Text;

    private static StyledText SizeLine(TuiSession session, string indent, string label, long size)
    {
        string numberTag = session.Theme.RowNumberTag;
        (string number, string unit) = SizeParts.Split(DiskSizeText.Format(size, session.Options.SizeText));
        return new TaggedText(session.Theme.BoxText)
            .Append(indent).AppendTagged(TuiTheme.BoldTag).Append(label).AppendTagged("[::-]").Append(" ")
            .AppendTagged(numberTag).Append(number).AppendTagged(TuiTheme.PlainTag).Append(unit).Append(" (")
            .AppendTagged(numberTag).Append(size.ToString(CultureInfo.InvariantCulture)).AppendTagged(TuiTheme.PlainTag).Append(" B)")
            .Text;
    }

    // All links to the file in the tree, itself included, in the order the totals met them.
    private static IReadOnlyList<DiskFile> HardLinksOf(DiskItem top, DiskItem item) => item is DiskFile { IsHardLinked: true } file
        ? [.. FilesBelow(top).Where(other => other.IsHardLinked && IdentityOf(other).Equals(IdentityOf(file)))]
        : [];

    private static (ulong? Device, ulong? Inode) IdentityOf(DiskFile file) => (file.Device, file.Inode);

    // Each directory's children in order, a child directory's files before what follows it. The stack is on the heap for a deep tree.
    private static IEnumerable<DiskFile> FilesBelow(DiskItem top)
    {
        Stack<DiskItem> unvisited = new([top]);
        while (unvisited.TryPop(out DiskItem? next))
        {
            if (next is DiskFile file)
            {
                yield return file;
            }

            foreach (DiskItem child in ChildrenOf(next).Reverse())
            {
                unvisited.Push(child);
            }
        }
    }

    private static IEnumerable<DiskItem> ChildrenOf(DiskItem item) => item is DiskDirectory directory ? directory.Children : [];
}
