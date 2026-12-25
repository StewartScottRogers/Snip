using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Searching;

/// <summary>What a search prints, resolved from the settings and from where it searches and prints to.</summary>
/// <param name="Printer">The printer's options. Its <c>Mode</c> is <see cref="OutputMode.Quiet"/> under <c>-q</c>.</param>
/// <param name="IsJson">Whether matches are printed as JSON messages.</param>
/// <param name="CountsFilesWithoutMatch">Whether a file counts as a match when nothing matches in it (<c>--files-without-match</c>).</param>
/// <param name="HasStatistics">Whether totals are kept, so that no file's search ends at its first match.</param>
/// <param name="NeedsMatches">Whether each match's place in its line is needed, not only the lines.</param>
/// <param name="FileSeparator">The line between two files' output; null for none.</param>
internal sealed record OutputSettings(
    StandardPrinterOptions Printer, bool IsJson, bool CountsFilesWithoutMatch, bool HasStatistics, bool NeedsMatches, byte[]? FileSeparator)
{
    /// <summary>Whether matching lines are printed, rather than a count, a path or nothing for each file.</summary>
    public bool PrintsLines => Printer.Mode == OutputMode.Standard;

    /// <summary>Whether a file's lines end with a message when it matches and holds a NUL byte.</summary>
    public bool PrintsBinaryMessage => PrintsLines && !IsJson;

    /// <summary>Whether a file's search ends at its first match. Under <c>--files-without-match</c> rg reads on, so an error later in the file is still reported.</summary>
    public bool StopsAtFirstMatch => !HasStatistics && !CountsFilesWithoutMatch && Printer.Mode is OutputMode.FilesWithMatches or OutputMode.Quiet;

    /// <summary>Whether the first file that counts as a match ends the run.</summary>
    public bool StopsAtFirstFile => !HasStatistics && Printer.Mode == OutputMode.Quiet;

    /// <summary>Whether <c>-c</c> counts matches rather than lines, as it does when they may cross lines.</summary>
    public bool CountsMatches => Printer is { MatchesCrossLines: true, Mode: OutputMode.Count };

    /// <summary>The same output for a search whose matches may cross lines, or not.</summary>
    /// <param name="matchesCrossLines">Whether they may.</param>
    public OutputSettings For(bool matchesCrossLines) => this with { Printer = Printer with { MatchesCrossLines = matchesCrossLines } };

    /// <summary>Resolves the settings.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="paths">Where the run searches.</param>
    /// <param name="colours">The colours and hyperlinks.</param>
    /// <param name="toTerminal">Whether standard output is a terminal: by default ripgrep then prints headings and line numbers.</param>
    public static OutputSettings From(RipgrepSettings settings, SearchPaths paths, RipgrepPrinterColours colours, bool toTerminal)
    {
        RipgrepSearchMode mode = ResolveMode(settings);
        bool isJson = mode == RipgrepSearchMode.Json;
        bool hasHeadings = !settings.Vimgrep && (settings.Heading ?? toTerminal);
        StandardPrinterOptions printer = WithSeparators(settings, PrinterFor(settings, mode, paths, toTerminal));

        // Without paths there is nothing to put in a heading, but the files are still set apart.
        printer = printer with
        {
            Stats = settings.Stats || isJson,
            Heading = hasHeadings && printer.WithFilename,
            Colours = colours.Colours,
            Hyperlinks = colours.Hyperlinks,
            ToTerminal = toTerminal,
        };
        return new OutputSettings(
            printer,
            isJson,
            mode == RipgrepSearchMode.FilesWithoutMatch,
            printer.Stats,
            NeedsEachMatch(printer, settings, mode),
            mode == RipgrepSearchMode.Standard ? FileSeparatorOf(printer, hasHeadings) : null);
    }

    /// <summary>How many lines are printed before each match.</summary>
    /// <param name="settings">The parsed settings.</param>
    public static ulong ContextBefore(RipgrepSettings settings) => settings.BeforeContext ?? settings.Context ?? 0;

    /// <summary>How many lines are printed after each match.</summary>
    /// <param name="settings">The parsed settings.</param>
    public static ulong ContextAfter(RipgrepSettings settings) => settings.AfterContext ?? settings.Context ?? 0;

    /// <summary>What is printed. As in ripgrep, <c>-v --count-matches</c> counts lines, and <c>-o -c</c> counts matches.</summary>
    /// <param name="settings">The parsed settings.</param>
    public static RipgrepSearchMode ResolveMode(RipgrepSettings settings) => settings.SearchMode switch
    {
        RipgrepSearchMode.CountMatches when settings.InvertMatch => RipgrepSearchMode.Count,
        RipgrepSearchMode.Count when settings.OnlyMatching => RipgrepSearchMode.CountMatches,
        RipgrepSearchMode mode => mode,
    };

    private static OutputMode PrinterMode(RipgrepSearchMode mode) => mode switch
    {
        RipgrepSearchMode.Count => OutputMode.Count,
        RipgrepSearchMode.CountMatches => OutputMode.CountMatches,
        RipgrepSearchMode.FilesWithMatches => OutputMode.FilesWithMatches,
        RipgrepSearchMode.FilesWithoutMatch => OutputMode.FilesWithoutMatch,
        _ => OutputMode.Standard,
    };

    private static StandardPrinterOptions PrinterFor(RipgrepSettings settings, RipgrepSearchMode mode, SearchPaths paths, bool toTerminal)
    {
        bool column = settings.Column ?? settings.Vimgrep;
        return new StandardPrinterOptions
        {
            Mode = settings.Quiet ? OutputMode.Quiet : PrinterMode(mode),
            WithFilename = settings.WithFilename ?? NamesFilesUnasked(settings, paths),
            LineNumber = settings.LineNumber ?? NumbersLinesUnasked(settings, column, paths, toTerminal),
            Column = column,
            ByteOffset = settings.ByteOffset,
            OnlyMatching = settings.OnlyMatching,
            Vimgrep = settings.Vimgrep,
            Trim = settings.Trim,
            MaxColumns = MaxColumnsOf(settings),
            MaxColumnsPreview = settings.MaxColumnsPreview,
            Null = settings.Null,
            IncludeZero = settings.IncludeZero,
            LineEnding = LineEndingOf(settings),
        };
    }

    private static byte[] LineEndingOf(RipgrepSettings settings) => InputSettings.TerminatorOf(settings) switch
    {
        LineTerminator.CarriageReturnLineFeed => "\r\n"u8.ToArray(),
        LineTerminator.Nul => [0],
        _ => "\n"u8.ToArray(),
    };

    private static StandardPrinterOptions WithSeparators(RipgrepSettings settings, StandardPrinterOptions printer) => printer with
    {
        ContextRequested = !settings.Passthru && (ContextBefore(settings) > 0 || ContextAfter(settings) > 0),
        ContextSeparator = settings.ContextSeparator is string separator ? EscapedText.Unescape(separator) : null,
        FieldMatchSeparator = EscapedText.Unescape(settings.FieldMatchSeparator),
        FieldContextSeparator = EscapedText.Unescape(settings.FieldContextSeparator),
        PathSeparator = settings.PathSeparator is { Length: > 0 } given ? EscapedText.Unescape(given)[0] : null,
    };

    private static bool NamesFilesUnasked(RipgrepSettings settings, SearchPaths paths) => settings.Vimgrep || !paths.IsOneFile;

    private static bool NumbersLinesUnasked(RipgrepSettings settings, bool hasColumn, SearchPaths paths, bool toTerminal) =>
        settings.Vimgrep || hasColumn || (toTerminal && !paths.IsOnlyStandardInput);

    // Zero means no limit.
    private static long? MaxColumnsOf(RipgrepSettings settings) =>
        settings.MaxColumns is ulong limit and > 0 ? (long)Math.Min(limit, long.MaxValue) : null;

    private static bool PrintsEachMatch(StandardPrinterOptions printer, RipgrepSettings settings) =>
        printer.Column || printer.Vimgrep || printer.OnlyMatching || settings.Replace is not null;

    private static bool NeedsEachMatch(StandardPrinterOptions printer, RipgrepSettings settings, RipgrepSearchMode mode) =>
        printer.Stats || mode == RipgrepSearchMode.CountMatches || PrintsEachMatch(printer, settings) || ColoursMatches(printer);

    private static bool ColoursMatches(StandardPrinterOptions printer) => printer.Colours is { Match.IsNone: false };

    private static byte[]? FileSeparatorOf(StandardPrinterOptions printer, bool hasHeadings)
    {
        if (hasHeadings)
        {
            return [];
        }

        return printer.ContextRequested ? printer.ContextSeparator : null;
    }
}
