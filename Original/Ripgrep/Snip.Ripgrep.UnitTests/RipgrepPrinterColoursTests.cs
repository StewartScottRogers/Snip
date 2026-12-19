using System.Text;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Printer.Standard;
using Snip.Ripgrep.Searcher.Preprocessing;

namespace Snip.Ripgrep;

/// <summary>Pins how <see cref="RipgrepPrinterColours"/> turns rg's colour and hyperlink flags into the printer's options.</summary>
[TestClass]
public sealed class RipgrepPrinterColoursTests
{
    private static readonly TerminalEnvironment Pipe = new(false, _ => null, IsWindows: true);

    private static readonly TerminalEnvironment Terminal = new(true, _ => null, IsWindows: true);

    [TestMethod]
    [DataRow("--color=always", false, true)]
    [DataRow("--color=ansi", false, true)]
    [DataRow("--color=never", true, false)]
    [DataRow("--color=auto", true, true)]
    [DataRow("--color=auto", false, false)]
    [DataRow("-p", false, true)]
    public void Resolve_ColorChoice_TurnsColourOnAsRgDoes(string flag, bool onTerminal, bool coloured)
    {
        RipgrepPrinterColours options = Resolve([flag, "x"], onTerminal ? Terminal : Pipe);

        Assert.AreEqual(coloured, options.Colours is not null);
    }

    [TestMethod]
    public void Resolve_Colors_ApplyOverTheDefaultsInOrder()
    {
        RipgrepPrinterColours options = Resolve(["--color=always", "--colors", "match:fg:green", "--colors", "highlight:bg:yellow", "x"], Pipe);

        ColourSpecs expected = ColourSpecs.Default(isWindows: true).Apply([UserColourSpec.Parse("match:fg:green"), UserColourSpec.Parse("highlight:bg:yellow")]);
        Assert.AreEqual(expected, options.Colours);
    }

    [TestMethod]
    public void Resolve_HyperlinkFormatAndHostnameBin_FillTheUrl()
    {
        RipgrepPrinterColours options = Resolve(["--color=always", "--hyperlink-format", "file://{host}{path}", "--hostname-bin", "hn", "x"], Pipe, "box\n");

        byte[]? url = options.Hyperlinks.Url("a.txt", null, null);

        Assert.AreEqual("file://box/C:/d/a.txt", Encoding.UTF8.GetString(url!));
    }

    [TestMethod]
    public void Resolve_NoHyperlinkFormat_WritesNoHyperlinks() =>
        Assert.IsNull(Resolve(["--color=always", "x"], Pipe).Hyperlinks.Url("a.txt", null, null));

    [TestMethod]
    public void Resolve_NullArguments_Throw()
    {
        RipgrepSettings settings = RipgrepSettings.Defaults;
        RipgrepHostname hostname = Hostname("box");
        Assert.ThrowsExactly<ArgumentNullException>(() => RipgrepPrinterColours.Resolve(null!, Pipe, hostname, path => path));
        Assert.ThrowsExactly<ArgumentNullException>(() => RipgrepPrinterColours.Resolve(settings, null!, hostname, path => path));
        Assert.ThrowsExactly<ArgumentNullException>(() => RipgrepPrinterColours.Resolve(settings, Pipe, null!, path => path));
    }

    private static RipgrepPrinterColours Resolve(string[] arguments, TerminalEnvironment terminal, string hostnameOutput = "box")
    {
        RipgrepSettings settings = RipgrepCommandLineParser.Parse(arguments, null, NoConfig.Instance).Settings!;
        return RipgrepPrinterColours.Resolve(settings, terminal, Hostname(hostnameOutput), path => @"C:\d\" + path);
    }

    private static RipgrepHostname Hostname(string output) =>
        new(new PrintingStarter(output), new ExecutableResolver(isWindows: false, null, _ => true), () => "system");

    private sealed class NoConfig : IRipgrepConfigFileReader
    {
        public static NoConfig Instance { get; } = new();

        public bool TryReadAllText(string path, out string contents, out string errorText)
        {
            contents = string.Empty;
            errorText = string.Empty;
            return false;
        }
    }

    private sealed class PrintingStarter(string output) : IChildProcessStarter
    {
        public IChildProcess Start(ChildProcessCommand command) => new PrintedProcess(Encoding.UTF8.GetBytes(output));
    }

    private sealed class PrintedProcess(byte[] output) : IChildProcess
    {
        public Stream StandardOutput { get; } = new MemoryStream(output);

        public int CloseOutputAndWaitForExit() => 0;

        public byte[] ReadStandardError() => [];

        public void Dispose()
        {
        }
    }
}
