using System.Globalization;
using System.Text;
using Snip.Ripgrep.Printer.Colours;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>
/// Writes paths and the fields before a line's content - path, line number, column and byte offset - each in its colour, as
/// rg 16.0.0 does. A hyperlink wraps the fields; the separator after the last field follows it.
/// </summary>
/// <param name="output">The output written to.</param>
/// <param name="options">The printer options.</param>
internal sealed class PreludeWriter(PrinterOutput output, StandardPrinterOptions options)
{
    /// <summary>Writes a path in the path colour, inside a hyperlink that has no line or column.</summary>
    /// <param name="path">The path.</param>
    public void WriteLinkedPath(PrintedPath path)
    {
        bool opened = output.StartHyperlink(options.Hyperlinks?.Url(path.Given, null, null));
        output.WriteColoured(options.SpecsInUse.Path, path.Printed);
        output.EndHyperlink(opened);
    }

    /// <summary>Writes a line's prelude.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="line">The line.</param>
    /// <param name="column">The 1-based column of the match the line is printed for, or <see langword="null"/> when rg did not find it.</param>
    /// <param name="offset">The byte offset printed by <c>-b</c>.</param>
    public void Write(PrintedPath path, SearchedLine line, long? column, long offset)
    {
        bool showsLineNumber = options.LineNumber || options.Vimgrep;
        bool opened = output.StartHyperlink(LineUrl(path, showsLineNumber ? line.LineNumber : null, column));
        byte[] separator = line.IsContext ? options.FieldContextSeparator : options.FieldMatchSeparator;
        byte[]? pending = WritePathField(path, separator);
        pending = WriteNumber(pending, showsLineNumber, options.SpecsInUse.Line, line.LineNumber, separator);
        pending = WriteNumber(pending, ShowsColumn(column), options.SpecsInUse.Column, column.GetValueOrDefault(), separator);
        pending = WriteNumber(pending, options.ByteOffset, options.SpecsInUse.Column, offset, separator);
        output.EndHyperlink(opened);
        output.Write(pending);
    }

    private bool ShowsColumn(long? column) => (options.Column || options.Vimgrep) && column is not null;

    // rg hyperlinks each line's prelude when there is a path, unless a heading already links it and the format has no {line}.
    private byte[]? LineUrl(PrintedPath path, long? lineNumber, long? column) =>
        LinksEachLine() ? options.Hyperlinks!.Url(path.Given, (ulong?)lineNumber, (ulong?)column) : null;

    private bool LinksEachLine() =>
        options.Hyperlinks is { } hyperlinks && (options.WithFilename || options.Heading) && (hyperlinks.IsLineDependent || !options.Heading);

    private byte[]? WritePathField(PrintedPath path, byte[] separator)
    {
        if (!options.WithFilename || options.Heading)
        {
            return null;
        }

        output.WriteColoured(options.SpecsInUse.Path, path.Printed);
        return options.Null ? [0] : separator;
    }

    private byte[]? WriteNumber(byte[]? pending, bool shown, ColourSpec spec, long value, byte[] separator)
    {
        if (!shown)
        {
            return pending;
        }

        output.Write(pending);
        output.WriteColoured(spec, Encoding.ASCII.GetBytes(value.ToString(CultureInfo.InvariantCulture)));
        return separator;
    }
}
