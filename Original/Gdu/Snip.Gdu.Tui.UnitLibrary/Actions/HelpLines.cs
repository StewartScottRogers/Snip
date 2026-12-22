namespace Snip.Gdu.Tui.Actions;

/// <summary>gdu 6.0.0's help, measured from the pinned binary.</summary>
internal static class HelpLines
{
    /// <summary>Gets the lines, in order.</summary>
    public static IReadOnlyList<HelpLine> All { get; } =
    [
        new("     up/down, k/j    ", "Move cursor up/down"),
        new("  pgup/pgdn, g/G     ", "Move cursor top/bottom"),
        new(" enter, right, l     ", "Go to directory/device"),
        new("         left, h     ", "Go to parent directory"),
        new("", ""),
        Key("r    ", "Rescan current directory", 'r'),
        Key("E    ", "Export analysis data to file as JSON", 'E'),
        Key("/    ", "Search items by name", '/'),
        Key("T    ", "Filter items by file type (extension)", 'T'),
        Key("a    ", "Toggle between showing disk usage and apparent size", 'a'),
        Key("B    ", "Toggle bar alignment to biggest file or directory", 'B'),
        Key("c    ", "Show/hide item count", 'c'),
        Key("m    ", "Show/hide latest mtime", 'm'),
        Key("b    ", "Spawn shell in current directory", 'b'),
        Key("q    ", "Quit gdu (asks to confirm after a long scan)"),
        Key("Q    ", "Quit gdu and print current directory path"),
        new("", ""),
        new("", "During a scan:"),
        new("             tab     ", "Preview results found so far", '\t'),
        new("             esc     ", "Stop scanning and keep results"),
        new("", ""),
        new("", "Item under cursor:"),
        Key("d    ", "Delete file or directory", 'd'),
        Key("e    ", "Empty file or directory", 'e'),
        Key("D    ", "Move file or directory to trash", 'D'),
        Key("space", "Mark file or directory for deletion", ' '),
        Key("p    ", "Print marked items paths to stdout after quitting", 'p'),
        Key("y    ", "Copy path of file or directory to clipboard", 'y'),
        Key("I    ", "Ignore file or directory", 'I'),
        Key("v    ", "Show content of file", 'v'),
        Key("o    ", "Open file or directory in external program", 'o'),
        Key("i    ", "Show info about item", 'i'),
        new("", ""),
        new("", "Sort by (twice toggles asc/desc):"),
        Key("n    ", "Sort by name (asc/desc)", 'n'),
        Key("s    ", "Sort by size (asc/desc)", 's'),
        Key("C    ", "Sort by item count (asc/desc)", 'C'),
        Key("M    ", "Sort by mtime (asc/desc)", 'M'),
    ];

    private static HelpLine Key(string key, string description, char actionKey = '\0') => new($"               {key} ", description, actionKey);
}
