namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Writes one file's lines as ripgrep's standard printer does: the prelude fields, <c>-o</c>, <c>--vimgrep</c>, <c>-r</c> and the context separators.</summary>
/// <param name="output">The output written to.</param>
/// <param name="options">The printer options.</param>
internal sealed class StandardLineWriter(CountingOutput output, StandardPrinterOptions options)
{
    private readonly LineContentWriter content = new(output, options);

    /// <summary>Writes one file's lines, with its heading or file separator first.</summary>
    /// <param name="file">The file's search result.</param>
    public void WriteFile(FileSearchResult file)
    {
        if (file.Lines.Count == 0)
        {
            return;
        }

        byte[] path = PrinterPath.Render(file.Path, options);
        WriteFilePrelude(path);
        long? previousLineNumber = null;
        foreach (SearchedLine line in file.Lines)
        {
            WriteContextBreak(previousLineNumber, line.LineNumber);
            WriteLine(path, line);
            previousLineNumber = line.LineNumber;
        }
    }

    private void WriteFilePrelude(byte[] path)
    {
        if (output.BytesWritten > 0)
        {
            WriteFileSeparator();
        }

        if (options.Heading)
        {
            output.Write(path);
            output.Write(options.Null ? (byte)0 : (byte)'\n');
        }
    }

    private void WriteFileSeparator()
    {
        if (options.Heading)
        {
            output.Write((byte)'\n');
        }
        else if (options.ContextRequested && options.ContextSeparator is byte[] separator)
        {
            output.Write(separator);
            output.Write((byte)'\n');
        }
    }

    private void WriteContextBreak(long? previousLineNumber, long lineNumber)
    {
        if (options.ContextRequested && options.ContextSeparator is byte[] separator
            && previousLineNumber is long previous && lineNumber != previous + 1)
        {
            output.Write(separator);
            output.Write((byte)'\n');
        }
    }

    private void WriteLine(byte[] path, SearchedLine line)
    {
        (byte[] bytes, IReadOnlyList<MatchSpan> matches) = LineReplacer.Apply(line.Bytes, line.Matches);
        if (line.IsContext || !(options.OnlyMatching || options.Vimgrep))
        {
            long? column = matches.Count > 0 ? matches[0].Start + 1 : null;
            WritePrelude(path, line, column, line.AbsoluteOffset);
            content.WriteLine(bytes, line.IsContext);
            return;
        }

        foreach (MatchSpan match in matches)
        {
            WritePrelude(path, line, match.Start + 1, line.AbsoluteOffset + match.Start);
            WriteMatchContent(bytes, match);
        }
    }

    private void WriteMatchContent(byte[] bytes, MatchSpan match)
    {
        if (options.OnlyMatching)
        {
            content.WriteMatch(bytes.AsSpan(match.Start, match.End - match.Start));
        }
        else
        {
            content.WriteLine(bytes, isContext: false);
        }
    }

    private void WritePrelude(byte[] path, SearchedLine line, long? column, long offset)
    {
        byte[] separator = line.IsContext ? options.FieldContextSeparator : options.FieldMatchSeparator;
        WritePathField(path, separator);
        WriteField(options.LineNumber || options.Vimgrep, line.LineNumber, separator);
        WriteField(ShowsColumn(line), column ?? 0, separator);
        WriteField(options.ByteOffset, offset, separator);
    }

    private bool ShowsColumn(SearchedLine line) => (options.Column || options.Vimgrep) && !line.IsContext;

    private void WritePathField(byte[] path, byte[] separator)
    {
        if (options.WithFilename && !options.Heading)
        {
            output.Write(path);
            output.Write(options.Null ? [0] : separator);
        }
    }

    private void WriteField(bool shown, long value, byte[] separator)
    {
        if (shown)
        {
            output.Write(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            output.Write(separator);
        }
    }
}
