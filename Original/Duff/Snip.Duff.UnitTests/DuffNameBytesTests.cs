using System.Text;

using Snip.Command.Abstractions;

namespace Snip.Duff;

/// <summary>A name that is not UTF-8 is compared and listed by its bytes, where standard output takes them (ADR-0467).</summary>
[TestClass]
public sealed class DuffNameBytesTests
{
    private const string Lookalike = "bad\uFFFD";

    // As Snip.UnixPaths reads the names bad, FF and c, 9B; a [DataRow] cannot hold them.
    private static readonly string Bad = "bad" + '\udcff';

    private static readonly string Control = "c" + '\udc9b';

    [TestMethod]
    [DataRow("-r", "d/FF\nd/9B\n")]
    [DataRow("-re", "d/9B\n")]
    [DataRow("-rt", "d/FF\nd/9B\n")]
    [DataRow("-r0", "d/FF\0d/9B\0")]
    public void Run_Walk_ListsTheNamesByTheirBytes(string option, string expected)
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFile("d/" + Bad, "x").AddFile("d/" + Control, "x");

        DuffRun run = DuffRun.Of(Command(fileSystem), string.Empty, option, "-f", string.Empty, "d");

        Assert.AreEqual(new DuffRun(0, Named(expected), string.Empty), run);
    }

    [TestMethod]
    public void Run_WalkOfAByteBesideAReplacementCharacterOfOtherContent_ReportsNothing()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFile("d/" + Bad, "1111").AddFile("d/" + Lookalike, "2222");

        DuffRun run = DuffRun.Of(Command(fileSystem), string.Empty, "-r", "d");

        Assert.AreEqual(new DuffRun(0, string.Empty, string.Empty), run);
    }

    [TestMethod]
    public void Run_ArgumentsWithBytes_AreListedAndNamedInWarnings()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile(Bad, "x").AddFile(Control, "x");
        DuffCommand command = Command(fileSystem, arguments => [.. arguments.Select(Named)]);

        DuffRun run = DuffRun.Of(command, string.Empty, "-f", "FF", "FF", "9B", "goneFF");

        Assert.AreEqual(new DuffRun(0, Named("FF\nFF\n9B\n"), Named("duff: goneFF: No such file or directory\n")), run);
    }

    [TestMethod]
    [DataRow('\n')]
    [DataRow('\0')]
    public void Run_NamesOnStandardInput_AreReadByTheirBytes(char terminator)
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile(Bad, "x").AddFile("ok", "x");
        byte[] names = [.. "bad"u8, 0xFF, (byte)terminator, .. "ok"u8];
        using StreamReader input = new(new MemoryStream(names), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
        using StringWriter output = new();
        using StringWriter error = new();
        string[] arguments = terminator == '\0' ? ["-0", "-f", ""] : ["-f", ""];

        int exitCode = Command(fileSystem).Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
        Assert.AreEqual($"{Bad}{terminator}ok{terminator}", output.ToString());
    }

    [TestMethod]
    public void Run_NamesLongerThanOneRead_AreWhole()
    {
        string name = new('a', 5000);
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile(name, "x").AddFile("ok", "x");
        using StreamReader input = new(new MemoryStream(Encoding.UTF8.GetBytes(name + "\nok\n")), new UTF8Encoding(false));
        using StringWriter output = new();

        Command(fileSystem).Run(new SnipInvocation(["-f", ""], input, output, TextWriter.Null, CancellationToken.None));

        Assert.AreEqual($"{name}\nok\n", output.ToString());
    }

    [TestMethod]
    public void Run_AtATerminal_WritesAByteThatIsAControlAsText()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile(Bad, "x").AddFile(Control, "x");
        DuffCommand command = Command(fileSystem, outputIsTerminal: true);

        DuffRun run = DuffRun.Of(command, string.Empty, "-f", string.Empty, Bad, Control, "gone" + Control);

        Assert.AreEqual(new DuffRun(0, $"{Bad}\nc\\x9B\n", "duff: gonec\\x9B: No such file or directory\n"), run);
    }

    // The .NET API and the MCP server take text, where the byte would be U+FFFD: the name of the file beside it.
    [TestMethod]
    public void Run_OutputThatTakesNoBytes_LeavesTheFileOut()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFile("d/" + Bad, "x").AddFile("d/" + Lookalike, "y").AddFile("d/ok", "x");
        DuffCommand command = new(fileSystem, fileSystem) { IsWindows = false };

        DuffRun run = DuffRun.Of(command, string.Empty, "-re", "d");

        Assert.AreEqual(string.Empty, run.Output);
        Assert.AreEqual("duff: d/bad\\xFF is a name that is not valid Unicode; skipping\n", run.Error);
    }

    [TestMethod]
    public void Run_HalfASurrogatePairOnWindows_IsLeftOutWhereOutputTakesBytes()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFile("d/" + Control, "x").AddFile("d/ok", "x");
        DuffCommand command = new(fileSystem, fileSystem) { IsWindows = true, OutputTakesBytes = _ => true };

        DuffRun run = DuffRun.Of(command, string.Empty, "-r", "d");

        Assert.AreEqual(new DuffRun(0, string.Empty, "duff: d/c\\uDC9B is a name that is not valid Unicode; skipping\n"), run);
    }

    private static string Named(string text) =>
        text.Replace("FF", Bad, StringComparison.Ordinal).Replace("9B", Control, StringComparison.Ordinal);

    private static DuffCommand Command(
        FakeDuffFileSystem fileSystem, Func<IReadOnlyList<string>, IReadOnlyList<string>>? arguments = null, bool outputIsTerminal = false) =>
        new(fileSystem, fileSystem)
        {
            IsWindows = false,
            KeepArgumentBytes = arguments ?? (given => given),
            OutputIsTerminal = _ => outputIsTerminal,
            ErrorIsTerminal = _ => outputIsTerminal,
            OutputTakesBytes = _ => true,
            WriteText = (writer, text) => writer.Write(text),
        };
}
