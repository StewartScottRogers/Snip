using System.Text;
using Snip.Ripgrep.Searcher.Preprocessing;

namespace Snip.Ripgrep;

/// <summary>
/// Pins what a coloured or hyperlinked run prints. Every expected text was measured on rg 16.0.0; <c>&lt;x&gt;</c> stands for
/// the escape sequence <c>ESC[xm</c>. The cases name the path's colour, because rg's default differs between platforms.
/// </summary>
[TestClass]
public sealed class RipgrepRunColourTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("-n --column hello docs/readme.md", "<0><32>3<0>:<0>1<0>:<0><1><31>hello<0> again <0><1><31>hello<0>\n")]
    [DataRow("--colors match:fg:green --colors highlight:bg:yellow hello docs/readme.md", "<0><43><0><1><32>hello<0><43> again <0><1><32>hello<0><43><0>\n")]
    [DataRow("-H -c hello docs/readme.md", "<0><34>docs/readme.md<0>:1\n")]
    [DataRow("-H hel bin.dat", "<0><34>bin.dat<0>: binary file matches (found \"\\0\" byte around offset 3)\n")]
    [DataRow("--files docs/readme.md", "<0><34>docs/readme.md<0>\n")]
    [DataRow("-M5 hello docs/readme.md", "[Omitted long line with 2 matches]\n")]
    [DataRow("--colors match:none -M5 hello docs/readme.md", "[Omitted long matching line]\n")]
    public void Run_ColourAlways_PrintsWhatRgPrints(string arguments, string expected) =>
        Assert.AreEqual(new RunResult(0, Escapes(expected), string.Empty), fixture.Run("--color=always --colors path:fg:blue " + arguments));

    [TestMethod]
    [DataRow("--color=auto", true, null, true)]
    [DataRow("--color=auto", true, "NO_COLOR", false)]
    [DataRow("--color=auto", false, null, false)]
    [DataRow("--color=always", false, "NO_COLOR", true)]
    [DataRow("--color=never", true, null, false)]
    [DataRow("--color=ansi", false, null, true)]
    [DataRow("--pretty", false, null, true)]
    public void Run_ColourChoice_AsksTheTerminalAndTheEnvironment(string choice, bool toTerminal, string? variable, bool isColoured)
    {
        fixture.Variables["TERM"] = "xterm";
        if (variable is not null)
        {
            fixture.Variables[variable] = "1";
        }

        fixture.Environment = fixture.Environment with { OutputIsTerminal = _ => toTerminal };

        string output = fixture.Run(choice + " --no-line-number hello src/sub/deep.txt").Output;

        Assert.AreEqual(isColoured ? Escapes("<0><1><31>hello<0>\n") : "hello\n", output);
    }

    [TestMethod]
    [DataRow("-H -n hello docs/readme.md", 35)]
    [DataRow("-H hel bin.dat", 63)]
    [DataRow("-H -l hello docs/readme.md", 0)]
    public void Run_ColouredStats_LeavesTheEscapeSequencesOutOfTheBytesPrinted(string arguments, int printed) =>
        StringAssert.Contains(fixture.Run("--color=always --stats " + arguments).Output, $"\n{printed} bytes printed\n");

    [TestMethod]
    public void Run_HyperlinkFormat_LinksThePathInTheWorkingDirectoryAndTheHostnameProgramsHost()
    {
        fixture.Environment = fixture.Environment with { Programs = new ExecutableResolver(false, null, _ => true), ProgramStarter = new HostnameStarter() };

        string output = fixture.Run("--color=always --colors path:fg:blue --hostname-bin hn --hyperlink-format x://{host}{path} -l hello docs").Output;

        StringAssert.StartsWith(output, "\u001b]8;;x://box.example/");
        StringAssert.EndsWith(output, Path.GetFileName(fixture.Root) + "/docs/readme.md\u001b\\" + Escapes(RipgrepFixture.Native("<0><34>docs/readme.md<0>")) + "\u001b]8;;\u001b\\\n");
    }

    [TestMethod]
    public void Run_HyperlinkFormatWithoutColour_LinksNothing() =>
        Assert.AreEqual("hello\n", fixture.Run("--hyperlink-format vscode hello src/sub/deep.txt").Output);

    [TestMethod]
    [DataRow("--colors nope hello", "rg: error parsing flag --colors: invalid color spec format: 'nope'. Valid format is '(path|line|column|match|highlight):(fg|bg|style):(value)'.\n")]
    [DataRow("--hyperlink-format x://{nope} hello", "rg: error parsing flag --hyperlink-format: invalid hyperlink format: invalid hyperlink format variable: 'nope', choose from: path, line, column, host, wslprefix\n")]
    public void Run_InvalidValue_PrintsRgsMessageAndExits2(string arguments, string error) =>
        Assert.AreEqual(new RunResult(2, string.Empty, error), fixture.Run(arguments));

    private static string Escapes(string text) => text.Replace("<", "\u001b[", StringComparison.Ordinal).Replace(">", "m", StringComparison.Ordinal);

    /// <summary>Starts a program that prints a hostname.</summary>
    private sealed class HostnameStarter : IChildProcessStarter
    {
        public IChildProcess Start(ChildProcessCommand command) => new HostnameProcess();
    }

    private sealed class HostnameProcess : IChildProcess
    {
        public Stream StandardOutput { get; } = new MemoryStream(Encoding.UTF8.GetBytes("box.example\n"));

        public byte[] ReadStandardError() => [];

        public int CloseOutputAndWaitForExit() => 0;

        public void Dispose()
        {
        }
    }
}
