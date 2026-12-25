namespace Snip.Duff;

/// <summary>
/// What a name with control characters does at a terminal: nothing, as it is written as text there, and as duff writes it anywhere else
/// (ADR-0415).
/// </summary>
[TestClass]
public sealed class DuffControlCharacterTests
{
    private const string Raw = "e\u001b[2J\n\u007f\u009bz";
    private const string Shown = @"e\x1B[2J\x0A\x7F\x9Bz";
    private const string Header = "\u001b[1m%n";

    [TestMethod]
    [DataRow("2 files in cluster 1 (1 bytes, digest 11f6ad8ec52a2984abaafd7c3b516503785c2072)\na/NAME\nNAME\n", "a/NAME", "NAME")]
    [DataRow("\u001b[1m2\na/NAME\nNAME\n", "-f", Header, "a/NAME", "NAME")]
    [DataRow("\u001b[1m2\0a/NAME\0NAME\0", "-0", "-f", Header, "a/NAME", "NAME")]
    [DataRow("NAME\n", "-e", "a/NAME", "NAME")]
    [DataRow("NAME\0", "-e0", "a/NAME", "NAME")]
    [DataRow("a/NAME\nNAME\n", "-t", "-f", "", "a/NAME", "NAME")]
    [DataRow("a/NAME\na/.NAME\n", "-ra", "-f", "", "a")]
    [DataRow("NAME/x\na/NAME\n", "-rq", "-f", "", "d", "NAME/", "a")]
    public void Run_NamesWithControlCharacters_AreTextOnlyWhenOutputIsATerminal(string expected, params string[] arguments)
    {
        foreach (bool isTerminal in new[] { true, false })
        {
            // Standard error is the opposite each time: it has no say.
            DuffRun run = Run(FilesOf(arguments), string.Empty, isTerminal, !isTerminal, arguments);

            Assert.AreEqual(new DuffRun(0, Named(expected, isTerminal), string.Empty), run);
        }
    }

    [TestMethod]
    public void Run_NamesFromStandardInput_AreTextOnlyWhenOutputIsATerminal()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a\u001b", "x").AddFile(Raw, "x");

        foreach (bool isTerminal in new[] { true, false })
        {
            string first = isTerminal ? @"a\x1B" : "a\u001b";
            DuffRun nulls = Run(fileSystem, $"a\u001b\0{Raw}\0", isTerminal, false, "-0", "-f", string.Empty);
            DuffRun lines = Run(fileSystem, "a\u001b\na\u001b\n", isTerminal, false, "-f", string.Empty);

            Assert.AreEqual(new DuffRun(0, Named($"{first}\0NAME\0", isTerminal), string.Empty), nulls);
            Assert.AreEqual(new DuffRun(0, $"{first}\n{first}\n", string.Empty), lines);
        }
    }

    [TestMethod]
    [DataRow("duff: NAME: Permission denied\n", "a", "NAME", "b")]
    [DataRow("duff: goneNAME: No such file or directory\n", "a", "goneNAME", "b")]
    [DataRow("duff: dNAME is a directory; skipping\n", "a", "dNAME/", "b")]
    [DataRow("duff: dNAME: Permission denied\n", "-r", "a", "dNAME", "b")]
    [DataRow("duff: Ignoring invalid sample limit NAME\n", "-l", "NAME", "a", "b")]
    [DataRow("", "-q", "a", "NAME", "goneNAME", "dNAME", "b")]
    public void Run_Warnings_ShowNamesAsTextOnlyWhenErrorIsATerminal(string expected, params string[] arguments)
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "x").AddFile("b", "x").AddFile(Raw, "x").AddDirectory("d" + Raw)
            .AddFailure("read:" + Raw, new UnauthorizedAccessException())
            .AddFailure("list:d" + Raw, new UnauthorizedAccessException());

        foreach (bool isTerminal in new[] { true, false })
        {
            DuffRun run = Run(fileSystem, string.Empty, !isTerminal, isTerminal, ["-f", string.Empty, .. arguments]);

            Assert.AreEqual(new DuffRun(0, "a\nb\n", Named(expected, isTerminal)), run);
        }
    }

    [TestMethod]
    [DataRow("duff: NAME is not a supported digest function\n", "-d", "NAME")]
    [DataRow("duff: invalid option -- 'ESC'\n", "-ESC")]
    public void Run_UsageErrors_ShowArgumentsAsTextOnlyWhenErrorIsATerminal(string expected, params string[] arguments)
    {
        foreach (bool isTerminal in new[] { true, false })
        {
            string[] given = [.. arguments.Select(argument => argument.Replace("ESC", "\u001b", StringComparison.Ordinal))];
            DuffRun run = Run(new FakeDuffFileSystem(), string.Empty, !isTerminal, isTerminal, given);

            Assert.AreEqual(1, run.ExitCode);
            Assert.AreEqual(Named(expected, isTerminal).Replace("ESC", isTerminal ? @"\x1B" : "\u001b", StringComparison.Ordinal), run.Error);
        }
    }

    // As the .NET API and the MCP server run it: with writers of their own, whatever the process's own streams are.
    [TestMethod]
    public void Run_WithWritersOfTheCaller_KeepsEveryCharacter()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile("a", "x").AddFile(Raw, "x");

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, "-e", "a", Raw, "gone" + Raw);

        Assert.AreEqual(new DuffRun(0, Raw + "\n", $"duff: gone{Raw}: No such file or directory\n"), run);
    }

    [TestMethod]
    public void IsTerminal_OnlyForTheConsolesOwnWriterThatIsNotRedirected()
    {
        using StringWriter console = new();
        using StringWriter callers = new();

        Assert.IsTrue(DuffCommand.IsTerminal(console, console, consoleIsRedirected: false));
        Assert.IsFalse(DuffCommand.IsTerminal(console, console, consoleIsRedirected: true));
        Assert.IsFalse(DuffCommand.IsTerminal(callers, console, consoleIsRedirected: false));
    }

    private static DuffRun Run(FakeDuffFileSystem fileSystem, string input, bool outputIsTerminal, bool errorIsTerminal, params string[] arguments)
    {
        DuffCommand command = new(fileSystem, fileSystem) { OutputIsTerminal = _ => outputIsTerminal, ErrorIsTerminal = _ => errorIsTerminal };
        return DuffRun.Of(command, input, [.. arguments.Select(argument => Named(argument, isText: false))]);
    }

    private static string Named(string text, bool isText) => text.Replace("NAME", isText ? Shown : Raw, StringComparison.Ordinal);

    // Raw is a file, or for -q the directory of the file x.
    private static FakeDuffFileSystem FilesOf(string[] arguments)
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("a").AddFile("a/" + Raw, "x").AddFile("a/." + Raw, arguments.Contains("-ra") ? "x" : "y");
        return arguments.Contains("-rq") ? fileSystem.AddDirectory(Raw).AddFile(Raw + "/x", "x") : fileSystem.AddFile(Raw, "x");
    }
}
