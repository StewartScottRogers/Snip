using Snip.Bat.Paging.Content;
using Snip.Bat.Paging.Ranges;

namespace Snip.Bat;

[TestClass]
public sealed class SimpleBatPrinterTests
{
    [TestMethod]
    public void HeaderSnipAndFooter_WriteNothing_AsBatsSimplePrinter()
    {
        using StringWriter output = new();
        BatSettings settings = BatSettings.Resolve(new Options.BatOptions(), new BatTestSystem().ToSystem(), TextWriter.Null);
        SimpleBatPrinter printer = new(settings, ContentType.Utf8, output);

        printer.PrintHeader(true);
        printer.PrintSnip();
        printer.PrintLine(new WalkedLine<byte[]>("a\n"u8.ToArray(), 1, false, false, new MaxBufferedLineNumber(1, true)));
        printer.PrintFooter();

        Assert.AreEqual("a\n", output.ToString());
    }
}
