using Snip.Bat.Paging.Content;
using Snip.Bat.Paging.Ranges;
using Snip.Command.Abstractions;

namespace Snip.Bat;

[TestClass]
public sealed class SimpleBatPrinterTests
{
    [TestMethod]
    public void HeaderSnipAndFooter_WriteNothing_AsBatsSimplePrinter()
    {
        using StringWriter output = new();
        BatSystem system = new BatTestSystem().ToSystem();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, TextWriter.Null, CancellationToken.None);
        TerminalState terminal = TerminalState.Of(system, invocation);
        BatSettings settings = BatSettings.Resolve(new Options.BatOptions(), system, terminal, new ColourSchemes.BatThemeChoice(system, invocation), TextWriter.Null);
        SimpleBatPrinter printer = new(settings, ContentType.Utf8, output);

        printer.PrintHeader(true);
        printer.PrintSnip();
        printer.PrintLine(new WalkedLine<byte[]>("a\n"u8.ToArray(), 1, false, false, new MaxBufferedLineNumber(1, true)));
        printer.PrintFooter();

        Assert.AreEqual("a\n", output.ToString());
    }
}
