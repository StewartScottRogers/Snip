using System.Xml.Linq;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>
/// openpyxl 3.1.5's <c>Text.content</c> (<c>openpyxl/cell/text.py</c>): a string item's plain <c>t</c>, then each rich
/// text run's <c>t</c>, joined; phonetic runs left out.
/// </summary>
internal static class XlsxText
{
    /// <summary>The text of a shared string's <c>si</c> or an inline string's <c>is</c>.</summary>
    /// <param name="item">The element.</param>
    /// <returns>Its text, without formatting.</returns>
    public static string Content(XElement item)
    {
        string plain = XlsxXml.Children(item, "t").LastOrDefault()?.Value ?? string.Empty;
        IEnumerable<string> runs = XlsxXml.Children(item, "r").Select(run => XlsxXml.Children(run, "t").LastOrDefault()?.Value ?? string.Empty);
        return plain + string.Concat(runs);
    }

    /// <summary>
    /// <c>read_string_table</c> (<c>openpyxl/reader/strings.py</c>): every <c>si</c>'s content, with <c>x005F_</c>
    /// removed.
    /// </summary>
    /// <param name="table">The shared string table's root.</param>
    /// <returns>The strings, in order.</returns>
    public static List<string> ReadSharedStrings(XElement table) =>
        [.. table.Descendants(XlsxXml.Main + "si").Select(item => Content(item).Replace("x005F_", string.Empty, StringComparison.Ordinal))];
}
