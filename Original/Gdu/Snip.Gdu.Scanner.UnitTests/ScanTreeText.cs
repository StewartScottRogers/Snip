namespace Snip.Gdu.Scanner;

/// <summary>Writes a scanned tree as one line per item, so two trees compare as text.</summary>
internal static class ScanTreeText
{
    public static string Describe(DiskItem item)
    {
        List<string> lines = [];
        Append(item, 0, lines);
        return string.Join('\n', lines);
    }

    private static void Append(DiskItem item, int depth, List<string> lines)
    {
        lines.Add($"{new string(' ', depth)}{item.Flag}{item.Name} asize={item.ApparentSize} dsize={item.DiskUsage} items={item.ItemCount} mtime={item.ModificationTime.ToUnixTimeSeconds()}");
        if (item is DiskDirectory directory)
        {
            foreach (DiskItem child in directory.Children)
            {
                Append(child, depth + 1, lines);
            }
        }
    }
}
