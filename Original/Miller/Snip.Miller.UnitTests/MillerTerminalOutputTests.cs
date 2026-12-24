using Snip.Command.Abstractions;

namespace Snip.Miller;

/// <summary>
/// What reaches a terminal when names and values hold control characters. Each expected output was measured with mlr
/// 6.24.0 at a pseudo-terminal on Linux with <c>-M</c>; <see cref="MillerOutputColoursTests"/> has the colours.
/// </summary>
[TestClass]
public sealed class MillerTerminalOutputTests
{
    /// <summary>A window title sequence in a value, a control in a name, and DEL.</summary>
    private const string Hostile = "a=x\u001b]0;owned\u0007y,b\u0001c=\u007f3\n";

    /// <summary>Names and values whose padding tells whether widths are measured before control characters become text.</summary>
    private const string HostileCsv = "a\u0001,b\n1,2\n\u0001\u0002\u0003,44\n";

    [TestMethod]
    [DataRow("--odkvp", "a=x^[]0;owned^Gy,b^Ac=^?3\n")]
    [DataRow("--ocsv", "a,b^Ac\nx^[]0;owned^Gy,^?3\n")]
    [DataRow("--ocsv --quote-all", "\"a\",\"b^Ac\"\n\"x^[]0;owned^Gy\",\"^?3\"\n")]
    [DataRow("--ocsv --ofs ^", "a^\"b^Ac\"\n\"x^[]0;owned^Gy\"^\"^?3\"\n", DisplayName = "CSV quotes what the replacement made special")]
    [DataRow("--ocsvlite", "a,b^Ac\nx^[]0;owned^Gy,^?3\n")]
    [DataRow("--otsv", "a\tb^Ac\nx^[]0;owned^Gy\t^?3\n")]
    [DataRow("--ojson", "[\n{\n  \"a\": \"x\\u001b]0;owned\\u0007y\",\n  \"b\\u0001c\": \"^?3\"\n}\n]\n")]
    [DataRow("--ojsonl", "{\"a\": \"x\\u001b]0;owned\\u0007y\", \"b\\u0001c\": \"^?3\"}\n")]
    [DataRow("--oxtab", "a  x^[]0;owned^Gy\nb^Ac ^?3\n")]
    [DataRow("--oxtab --xvright", "a  x^[]0;owned^Gy\nb^Ac          ^?3\n")]
    [DataRow("--opprint", "a          b^Ac\nx^[]0;owned^Gy ^?3\n")]
    [DataRow("--omd", "| a | b^Ac |\n| --- | --- |\n| x^[]0;owned^Gy | ^?3 |\n")]
    [DataRow("--ofs \\x1b --ops \\x01", "a\u0001x^[]0;owned^Gy\u001bb^Ac\u0001^?3\n", DisplayName = "separators the user gave stay")]
    public void Run_AtATerminal_WritesControlCharactersInNamesAndValuesAsText(string flags, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), RunAtTerminal(Hostile, [.. flags.Split(' '), "cat"]));

    [TestMethod]
    [DataRow("--opprint", "a^A b\n1 2\n^A^B^C  44\n")]
    [DataRow("--opprint --right", "a^A  b\n1  2\n ^A^B^C 44\n")]
    [DataRow("--opprint --barred", "+---+----+\n| a^A | b  |\n+---+----+\n| 1 | 2  |\n| ^A^B^C  | 44 |\n+---+----+\n")]
    [DataRow("--obox", "┌───┬────┐\n│ a^A │ b  │\n├───┼────┤\n│ 1 │ 2  │\n├───┼────┤\n│ ^A^B^C  │ 44 │\n└───┴────┘\n")]
    [DataRow("--oxtab --xvright", "a^A 1\nb 2\n\na^A   ^A^B^C\nb 44\n")]
    [DataRow("--omd --omd-aligned", "| a^A   | b   |\n| --- | --- |\n| 1   | 2   |\n| ^A^B^C    | 44  |\n")]
    public void Run_AtATerminal_PadsByTheWidthBeforeTheReplacement(string flags, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), RunAtTerminal(HostileCsv, ["--icsv", .. flags.Split(' '), "cat"]));

    [TestMethod]
    public void Run_AtATerminal_ReplacesInNestedJsonAndInJsonTextInsideOtherFormats()
    {
        const string nested = "{\"k\\u001b\":{\"n\\u007f\":[\"\\u001b[2J\",3,\"\\u007f\"]}}\n";

        Assert.AreEqual((0, "{\"k\\u001b\": {\"n^?\": [\"\\u001b[2J\", 3, \"^?\"]}}\n", string.Empty), RunAtTerminal(nested, "--ijson", "--ojsonl", "cat"));
        Assert.AreEqual((0, "k^[ {\n  \"n^?\": [\"\\u001b[2J\", 3, \"^?\"]\n}\n", string.Empty), RunAtTerminal(nested, "--ijson", "--oxtab", "--no-auto-flatten", "cat"));
    }

    [TestMethod]
    [DataRow("emit $*", "a=x^[]0;owned^Gy\nb^Ac=^?3\n", DisplayName = "emit")]
    [DataRow("emit1 {\"\\x1b\": \"\\x7f\"}", "^[=^?\n", DisplayName = "emit1")]
    public void Run_RecordsTheDslAddsAtATerminal_AreWrittenAsText(string program, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), RunAtTerminal(Hostile, "put", "-q", program));

    [TestMethod]
    [DataRow("print $a", "x\u001b]0;owned\u0007y\n", "")]
    [DataRow("printn $a", "x\u001b]0;owned\u0007y", "")]
    [DataRow("print > stdout, $a", "x\u001b]0;owned\u0007y\n", "")]
    [DataRow("eprint $a", "", "x\u001b]0;owned\u0007y\n")]
    [DataRow("print > stderr, $a", "", "x\u001b]0;owned\u0007y\n")]
    [DataRow("tee > stdout, $*", Hostile, "")]
    [DataRow("tee > stderr, $*", "", Hostile)]
    [DataRow("emit > stdout, mapsum($*, {})", Hostile, "")]
    [DataRow("emit > stderr, mapsum($*, {})", "", Hostile)]
    [DataRow("dump {\"d\": $[[[2]]]}", "{\n  \"d\": \"\u007f3\"\n}\n", "")]
    public void Run_DslTextAndRedirectsAtATerminal_KeepTheirCharacters(string program, string expectedOutput, string expectedError) =>
        Assert.AreEqual((0, expectedOutput, expectedError), RunAtTerminal(Hostile, "put", "-q", program));

    [TestMethod]
    public void Run_NidxAtATerminal_KeepsItsCharacters() =>
        Assert.AreEqual((0, "x\u001b]0;owned\u0007y \u007f3\n", string.Empty), RunAtTerminal(Hostile, "--onidx", "cat"));

    [TestMethod]
    public void Run_YamlAtATerminal_WritesYamlsOwnEscapes() =>
        Assert.AreEqual((0, "- a: \"x\\e]0;owned\\ay\"\n  \"b\\x01c\": \"\\x7F3\"\n", string.Empty), RunAtTerminal(Hostile, "--oyaml", "cat"));

    [TestMethod]
    public void Run_TeeVerbAtATerminal_WritesTheFileUnchanged()
    {
        FakeMillerSystem system = new() { OutputIsTerminal = true };

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, Hostile, "-M", "tee", "copy");

        Assert.AreEqual((0, "a=x^[]0;owned^Gy,b^Ac=^?3\n", string.Empty), (exitCode, output, error));
        Assert.AreEqual(Hostile, system.Files.Files["copy"]);
    }

    [TestMethod]
    [DataRow("--odkvp", Hostile)]
    [DataRow("--ocsv", "a,b\u0001c\nx\u001b]0;owned\u0007y,\u007f3\n")]
    [DataRow("--ojsonl", "{\"a\": \"x\\u001b]0;owned\\u0007y\", \"b\\u0001c\": \"\u007f3\"}\n")]
    [DataRow("--opprint", "a          b\u0001c\nx\u001b]0;owned\u0007y \u007f3\n")]
    public void Run_PassTerminalEscapesOrNoTerminal_KeepsEveryCharacter(string format, string expected)
    {
        Assert.AreEqual((0, expected, string.Empty), RunAtTerminal(Hostile, "--pass-terminal-escapes", format, "cat"));
        Assert.AreEqual((0, expected, string.Empty), FakeMillerSystem.RunWith(new FakeMillerSystem(), Hostile, format, "cat"));
    }

    [TestMethod]
    public void Run_RealSystemWithAWriterOfItsOwn_IsNotATerminal()
    {
        // As the .NET API and the MCP server run it.
        using StringReader input = new(Hostile);
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new MillerCommand().Run(new SnipInvocation(["-n", "put", "end{emit {\"k\": \"\\x1b\"}}"], input, output, error, CancellationToken.None));

        Assert.AreEqual((0, "k=\u001b\n", string.Empty), (exitCode, output.ToString(), error.ToString()));
    }

    [TestMethod]
    [DataRow(true, false, false, true, DisplayName = "the console's writer at a terminal")]
    [DataRow(true, true, false, false, DisplayName = "the console's writer to a file or pipe")]
    [DataRow(false, false, false, false, DisplayName = "another writer")]
    [DataRow(false, true, true, true, DisplayName = "the pipe of an MSYS terminal")]
    public void IsProcessTerminal_OutputAndRedirection_TellsWhetherItIsTheTerminal(bool isConsoleWriter, bool isRedirected, bool isMsysTerminal, bool expected)
    {
        using StringWriter console = new();
        using StringWriter other = new();

        Assert.AreEqual(expected, MillerSystem.IsProcessTerminal(isConsoleWriter ? console : other, console, isRedirected, isMsysTerminal));
    }

    private static (int ExitCode, string Output, string Error) RunAtTerminal(string standardInput, params string[] arguments) =>
        FakeMillerSystem.RunWith(new FakeMillerSystem { OutputIsTerminal = true }, standardInput, ["-M", .. arguments]);
}
