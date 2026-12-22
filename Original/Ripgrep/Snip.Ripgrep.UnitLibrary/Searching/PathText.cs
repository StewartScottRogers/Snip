using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Searching;

/// <summary>Prints a path alone, as the printer prints it before a line.</summary>
internal static class PathText
{
    /// <summary>The path's bytes, with <c>--path-separator</c> applied.</summary>
    /// <param name="path">The path.</param>
    /// <param name="printer">The printer's options.</param>
    public static byte[] Render(string path, StandardPrinterOptions printer) => RenderLine(path, printer)[..^1];

    /// <summary>The path's bytes and the line feed that ends it, or with <c>-0</c> a NUL.</summary>
    /// <param name="path">The path.</param>
    /// <param name="printer">The printer's options.</param>
    public static byte[] RenderLine(string path, StandardPrinterOptions printer)
    {
        // A file without a match prints exactly that in this mode.
        using MemoryStream line = new();
        StandardPrinterOptions pathOnly = new() { Mode = OutputMode.FilesWithoutMatch, Null = printer.Null, PathSeparator = printer.PathSeparator };
        new StandardPrinter(line, pathOnly, TimeProvider.System).Print(new FileSearchResult(path, [], 0, TimeSpan.Zero));
        return line.ToArray();
    }
}
