using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;

namespace Snip.Eza.Render.UnitTests.Long;

/// <summary>Builds long-view rows from plain cell texts, as measured from eza 0.23.5.</summary>
internal static class LongFixture
{
    /// <summary>The date eza's default style prints for 4 March 2025 in an earlier year.</summary>
    internal const string March2025 = " 4 Mar  2025";

    /// <summary>Turns each middle dot into a space, so expected lines show every space.</summary>
    internal static string Spaced(string dotted) => dotted.Replace('·', ' ');

    /// <summary>A row whose last text is the name and the rest are cells, each as wide as its text.</summary>
    internal static LongRow Row(params string[] texts) =>
        new([.. texts[..^1].Select(Plain)], Plain(texts[^1]));

    /// <summary>A cell as wide as its text.</summary>
    internal static GridCell Plain(string text) => new(text, text.Length);

    /// <summary>The measured Windows fixture: a.txt (6 bytes), big.bin (1.5M), read-only ro.txt and sub.</summary>
    internal static LongRow[] WindowsRows() =>
    [
        Row("-a---", "6", March2025, "a.txt"),
        Row("-a---", "1.5M", March2025, "big.bin"),
        Row("-ar--", "1", March2025, "ro.txt"),
        Row("d----", "-", March2025, "sub"),
    ];

    /// <summary>The Windows fixture's columns: attributes, size and modified date.</summary>
    internal static LongColumn[] WindowsColumns { get; } = [LongColumn.Permissions, LongColumn.Size, LongColumn.Modified];

    /// <summary>A listing of the rows on Windows.</summary>
    internal static LongListing Windows(LongRow[] rows, bool header, LongColumn[]? columns = null) =>
        new(columns ?? WindowsColumns, rows, header, UnderlineHeader: false, Windows: true);

    /// <summary>Name-only rows (every column suppressed) for the names given.</summary>
    internal static LongListing NamesOnly(bool header, params string[] names) =>
        new([], [.. names.Select(name => Row(name))], header, UnderlineHeader: false, Windows: true);
}
