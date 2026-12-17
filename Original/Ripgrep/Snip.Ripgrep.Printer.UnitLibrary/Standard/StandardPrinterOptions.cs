namespace Snip.Ripgrep.Printer.Standard;

/// <summary>The output options of ripgrep's standard and summary printers, already resolved from the command line.</summary>
public sealed class StandardPrinterOptions
{
    /// <summary>Gets what is printed for each file.</summary>
    public OutputMode Mode { get; init; } = OutputMode.Standard;

    /// <summary>Gets whether each line (or count) shows its path (<c>-H</c>; <c>-I</c> turns it off).</summary>
    public bool WithFilename { get; init; }

    /// <summary>Gets whether the path is printed once above a file's lines (<c>--heading</c>).</summary>
    public bool Heading { get; init; }

    /// <summary>Gets whether each line shows its line number (<c>-n</c>; <c>-N</c> turns it off).</summary>
    public bool LineNumber { get; init; }

    /// <summary>Gets whether each match line shows the 1-based byte column of its first match (<c>--column</c>).</summary>
    public bool Column { get; init; }

    /// <summary>Gets whether each line shows its byte offset in the file (<c>-b</c>).</summary>
    public bool ByteOffset { get; init; }

    /// <summary>Gets whether only the matched parts are printed, one per line (<c>-o</c>).</summary>
    public bool OnlyMatching { get; init; }

    /// <summary>Gets whether each match is printed on its own line with its line number and column (<c>--vimgrep</c>).</summary>
    public bool Vimgrep { get; init; }

    /// <summary>Gets whether leading ASCII whitespace is removed from each printed line (<c>--trim</c>).</summary>
    public bool Trim { get; init; }

    /// <summary>Gets the longest line, in bytes, printed whole (<c>-M</c>), or <see langword="null"/> for no limit.</summary>
    public long? MaxColumns { get; init; }

    /// <summary>Gets whether a line longer than <see cref="MaxColumns"/> is printed as a preview (<c>--max-columns-preview</c>).</summary>
    public bool MaxColumnsPreview { get; init; }

    /// <summary>Gets whether context lines were asked for (<c>-A</c>, <c>-B</c> or <c>-C</c> above zero).</summary>
    public bool ContextRequested { get; init; }

    /// <summary>Gets the line between context groups (<c>--context-separator</c>), or <see langword="null"/> for none (<c>--no-context-separator</c>).</summary>
    public byte[]? ContextSeparator { get; init; } = "--"u8.ToArray();

    /// <summary>Gets the bytes after each field of a matching line (<c>--field-match-separator</c>).</summary>
    public byte[] FieldMatchSeparator { get; init; } = ":"u8.ToArray();

    /// <summary>Gets the bytes after each field of a context line (<c>--field-context-separator</c>).</summary>
    public byte[] FieldContextSeparator { get; init; } = "-"u8.ToArray();

    /// <summary>Gets whether a NUL byte follows each path in place of its separator (<c>-0</c>).</summary>
    public bool Null { get; init; }

    /// <summary>Gets the byte that replaces each path separator (<c>--path-separator</c>), or <see langword="null"/> to keep them.</summary>
    public byte? PathSeparator { get; init; }

    /// <summary>Gets whether a backslash counts as a path separator for <see cref="PathSeparator"/>; true on Windows.</summary>
    public bool BackslashIsPathSeparator { get; init; } = OperatingSystem.IsWindows();

    /// <summary>Gets whether <c>-c</c> and <c>--count-matches</c> also print files with a count of zero (<c>--include-zero</c>).</summary>
    public bool IncludeZero { get; init; }

    /// <summary>Gets whether the statistics block is printed after the search (<c>--stats</c>).</summary>
    public bool Stats { get; init; }
}
