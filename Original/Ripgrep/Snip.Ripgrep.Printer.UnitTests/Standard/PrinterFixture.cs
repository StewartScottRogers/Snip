using System.Text;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>The files ripgrep 16.0.0 was measured on, as the searcher would hand them to the printer.</summary>
internal static class PrinterFixture
{
    /// <summary>a.txt searched for <c>alpha</c>: lines 1, 3 and 7 match, 4 matches, 60 bytes.</summary>
    public static FileSearchResult AlphaInA(TimeSpan elapsed = default) => File(
        "a.txt",
        60,
        elapsed,
        Line(1, 0, "alpha beta alpha\n", (0, 5), (11, 16)),
        Line(3, 25, "delta alpha\n", (6, 11)),
        Line(7, 54, "alpha\n", (0, 5)));

    /// <summary>b.txt (<c>nothing</c>) searched for <c>alpha</c>: no match, 8 bytes.</summary>
    public static FileSearchResult NothingInB(TimeSpan elapsed = default) => File("b.txt", 8, elapsed);

    /// <summary>sub/c.txt searched for <c>alpha</c>: line 1 matches, 6 bytes.</summary>
    public static FileSearchResult AlphaInC(string path = "sub/c.txt") => File(path, 6, default, Line(1, 0, "alpha\n", (0, 5)));

    /// <summary>Builds a file result.</summary>
    public static FileSearchResult File(string path, long bytesSearched, TimeSpan elapsed, params SearchedLine[] lines) =>
        new(path, lines, bytesSearched, elapsed);

    /// <summary>Builds a matching line.</summary>
    public static SearchedLine Line(long number, long offset, string text, params (int Start, int End)[] matches) =>
        new(number, offset, Encoding.UTF8.GetBytes(text), [.. matches.Select(match => new MatchSpan(match.Start, match.End))]);

    /// <summary>Builds a context line.</summary>
    public static SearchedLine Context(long number, long offset, string text) =>
        new(number, offset, Encoding.UTF8.GetBytes(text), [], IsContext: true);

    /// <summary>Gives every match in a file the same replacement, as <c>-r</c> does.</summary>
    public static FileSearchResult Replaced(FileSearchResult file, string replacement) => file with
    {
        Lines = [.. file.Lines.Select(line => line with
        {
            Matches = [.. line.Matches.Select(match => match with { Replacement = Encoding.UTF8.GetBytes(replacement) })],
        })],
    };

    /// <summary>Prints files and returns the output as text.</summary>
    public static string Print(StandardPrinterOptions options, params FileSearchResult[] files) =>
        Print(options, new SteppingTimeProvider(), files);

    /// <summary>Prints files with a given clock and returns the output as text.</summary>
    public static string Print(StandardPrinterOptions options, TimeProvider timeProvider, params FileSearchResult[] files)
    {
        using MemoryStream stream = new();
        StandardPrinter printer = new(stream, options, timeProvider);
        foreach (FileSearchResult file in files)
        {
            printer.Print(file);
        }

        printer.Finish();
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
