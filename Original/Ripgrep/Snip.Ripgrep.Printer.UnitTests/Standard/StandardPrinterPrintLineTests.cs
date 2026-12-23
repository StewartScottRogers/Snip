using System.Text;
using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>Pins what <see cref="StandardPrinter"/> prints for a file handed over line by line.</summary>
[TestClass]
public sealed class StandardPrinterPrintLineTests
{
    [TestMethod]
    public void PrintLine_BeforeTheFileEnds_IsPrintedAtOnce()
    {
        using MemoryStream stream = new();
        StandardPrinter printer = new(stream, new StandardPrinterOptions { Heading = true, WithFilename = true, LineNumber = true, ContextRequested = true }, TimeProvider.System);

        printer.PrintLine("a.txt", Line(1, 0, "alpha\n", (0, 5)));
        string first = Text(stream);
        printer.PrintLine("a.txt", Line(3, 12, "alpha\n", (0, 5)));
        printer.PrintContextBreak();
        printer.EndFile(new FileSearchTotals("a.txt", 2, 2, 18, TimeSpan.Zero));
        printer.PrintLine("b.txt", Line(9, 0, "alpha\n", (0, 5)));

        Assert.AreEqual("a.txt\n1:alpha\n", first);
        Assert.AreEqual("a.txt\n1:alpha\n--\n3:alpha\n--\n\nb.txt\n9:alpha\n", Text(stream));
        Assert.AreEqual(2, printer.Statistics.MatchedLines);
    }

    [TestMethod]
    public void PrintContextBreak_WithoutContext_PrintsNothing()
    {
        using MemoryStream stream = new();

        new StandardPrinter(stream, new StandardPrinterOptions(), TimeProvider.System).PrintContextBreak();

        Assert.AreEqual(0L, stream.Length);
    }

    private static string Text(MemoryStream stream) => Encoding.UTF8.GetString(stream.ToArray());
}
