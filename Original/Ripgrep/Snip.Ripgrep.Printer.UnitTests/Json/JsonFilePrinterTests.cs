using System.Text;
using Snip.Ripgrep.Printer.Json;
using Snip.Ripgrep.Printer.Standard;
using Snip.Ripgrep.Printer.UnitTests.Standard;

namespace Snip.Ripgrep.Printer.UnitTests.Json;

[TestClass]
public sealed class JsonFilePrinterTests
{
    private static readonly FileSearchTotals Totals = new("a.txt", 1, 1, 6, TimeSpan.Zero);

    [TestMethod]
    public void PrintLine_BeforeTheFileEnds_WritesBeginAndTheMatch()
    {
        using MemoryStream stream = new();
        JsonFilePrinter printer = new(stream, "a.txt", (byte)'\n');

        printer.PrintLine(PrinterFixture.Line(1, 0, "alpha\n", (0, 5)));
        string[] types = Types(stream);
        long printed = printer.BytesPrinted;
        printer.End(Totals);

        CollectionAssert.AreEqual(new[] { "begin", "match" }, types);
        CollectionAssert.AreEqual(new[] { "begin", "match", "end" }, Types(stream));
        Assert.AreEqual(printed, printer.BytesPrinted);
    }

    [TestMethod]
    public void End_NoLinePrinted_WritesNothing()
    {
        using MemoryStream stream = new();

        new JsonFilePrinter(stream, "a.txt", (byte)'\n').End(Totals);

        Assert.AreEqual(0L, stream.Length);
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        JsonFilePrinter printer = new(Stream.Null, "a.txt", (byte)'\n');

        Assert.ThrowsExactly<ArgumentNullException>(() => printer.PrintLine(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => printer.End(null!));
    }

    private static string[] Types(MemoryStream stream) =>
        [.. Encoding.UTF8.GetString(stream.ToArray()).TrimEnd('\n').Split('\n').Select(message => message.Split('"')[3])];
}
