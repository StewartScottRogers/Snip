namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Writes one file's lines as ripgrep's standard printer does: the heading, the prelude fields, <c>-o</c>, <c>--vimgrep</c>, <c>-r</c> and the context separators.</summary>
/// <param name="output">The output written to.</param>
/// <param name="options">The printer options.</param>
internal sealed class StandardLineWriter(PrinterOutput output, StandardPrinterOptions options)
{
    private readonly LineContentWriter content = new(output, options);

    private readonly PreludeWriter prelude = new(output, options);

    /// <summary>Writes one file's lines, with its heading or file separator first.</summary>
    /// <param name="file">The file's search result.</param>
    public void WriteFile(FileSearchResult file)
    {
        if (file.Lines.Count == 0)
        {
            return;
        }

        PrintedPath path = new(file.Path, PrinterPath.Render(file.Path, options));
        WriteFilePrelude(path);
        long? previousLineNumber = null;
        foreach (SearchedLine line in file.Lines)
        {
            WriteContextBreak(previousLineNumber, line.LineNumber);
            WriteLine(path, line);
            previousLineNumber = line.LineNumber;
        }
    }

    private void WriteFilePrelude(PrintedPath path)
    {
        if (output.BytesWritten > 0)
        {
            WriteFileSeparator();
        }

        if (options.Heading)
        {
            prelude.WriteLinkedPath(path);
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

    private void WriteLine(PrintedPath path, SearchedLine line)
    {
        (byte[] bytes, IReadOnlyList<MatchSpan> matches) = LineReplacer.Apply(line.Bytes, line.Matches);
        bool recordsMatches = NeedsEachMatch(line.Matches);
        PrintedLine printed = new(line.IsContext, recordsMatches ? matches : [], recordsMatches ? line.Matches.Count : 0);
        if (printed.RecordedMatches.Count == 0)
        {
            prelude.Write(path, line, null, line.AbsoluteOffset);
            content.WriteLine(bytes, printed);
        }
        else if (options.OnlyMatching || options.Vimgrep)
        {
            WriteEachMatch(path, line, bytes, printed);
        }
        else
        {
            prelude.Write(path, line, matches[0].Start + 1, line.AbsoluteOffset);
            content.WriteColouredLine(bytes, matches, printed);
        }
    }

    // rg's needs_match_granularity: only then does it find each match, which colours them and decides -M's messages.
    private bool NeedsEachMatch(IReadOnlyList<MatchSpan> originalMatches) =>
        ColoursMatches() || FieldsNeedEachMatch() || originalMatches.Any(match => match.Replacement is not null);

    private bool ColoursMatches() => options.Colours is { Match.IsNone: false };

    private bool FieldsNeedEachMatch() => options.Column || options.Vimgrep || options.OnlyMatching || options.Stats;

    private void WriteEachMatch(PrintedPath path, SearchedLine line, byte[] bytes, PrintedLine printed)
    {
        foreach (MatchSpan match in printed.RecordedMatches)
        {
            prelude.Write(path, line, match.Start + 1, line.AbsoluteOffset + match.Start);
            if (options.OnlyMatching)
            {
                content.WriteColouredLine(bytes.AsSpan(match.Start, match.End - match.Start), [new MatchSpan(0, match.End - match.Start)], printed);
            }
            else
            {
                content.WriteColouredLine(bytes, [match], printed);
            }
        }
    }
}
