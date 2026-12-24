using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Searching;

/// <summary>Prints a path alone, in its colour and hyperlink, as the printer prints it before a count.</summary>
internal static class PathText
{
    /// <summary>The path's bytes, with <c>--path-separator</c>, colour and hyperlink applied.</summary>
    /// <param name="path">The path.</param>
    /// <param name="printer">The printer's options.</param>
    public static byte[] Render(string path, StandardPrinterOptions printer) => RenderLine(path, printer)[..^1];

    /// <summary>The path's bytes and the line feed that ends it, also under <c>--crlf</c> and <c>--null-data</c>, or with <c>-0</c> a NUL.</summary>
    /// <param name="path">The path.</param>
    /// <param name="printer">The printer's options.</param>
    public static byte[] RenderLine(string path, StandardPrinterOptions printer)
    {
        // A file without a match prints exactly that in this mode.
        using MemoryStream line = new();
        StandardPrinterOptions pathOnly = printer with { Mode = OutputMode.FilesWithoutMatch, LineEnding = "\n"u8.ToArray() };
        new StandardPrinter(line, pathOnly, TimeProvider.System).EndFile(new FileSearchTotals(path, 0, 0, 0, TimeSpan.Zero));
        return line.ToArray();
    }
}
