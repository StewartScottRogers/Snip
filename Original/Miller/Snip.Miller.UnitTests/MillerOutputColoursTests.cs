using Snip.Command.Abstractions;

namespace Snip.Miller;

/// <summary>
/// When <c>snip data</c> writes colours and which. The expected outputs were measured with mlr 6.24.0, those at a terminal at a
/// pseudo-terminal on Linux. In them <c>~</c> stands for ESC.
/// </summary>
[TestClass]
public sealed class MillerOutputColoursTests
{
    private const string Record = "a=1\n";
    private const string Coloured = "~[1m~[4ma~[0m=1~[0m\n";

    [TestMethod]
    [DataRow("--odkvp", Coloured)]
    [DataRow("--ocsv", "~[1m~[4ma~[0m\n1~[0m\n")]
    [DataRow("--ojson", "[\n{\n  ~[1m~[4m\"a\"~[0m: 1~[0m\n}\n]\n")]
    [DataRow("--oxtab", "~[1m~[4ma~[0m 1~[0m\n")]
    [DataRow("--opprint", "~[1m~[4ma~[0m\n1~[0m\n")]
    [DataRow("--onidx", "1\n")]
    [DataRow("--oyaml", "- a: 1\n")]
    [DataRow("--key-color red", "~[1;31ma~[0m=1~[0m\n")]
    [DataRow("--value-color 33", "~[1m~[4ma~[0m=~[1;38;5;33m1~[0m\n")]
    [DataRow("-C", Coloured)]
    [DataRow("-M", Record)]
    [DataRow("-C -M", Record)]
    [DataRow("-M -C", Coloured)]
    public void Run_AtATerminal_ColoursUnlessToldNotTo(string flags, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), Run(Terminal(), Record, [.. flags.Split(' '), "cat"]));

    [TestMethod]
    [DataRow("NO_COLOR=1", false, "", Record)]
    [DataRow("NO_COLOR=", true, "", Coloured)]
    [DataRow("NO_COLOR=1", true, "", Record)]
    [DataRow("MLR_NO_COLOR=1", true, "", Record)]
    [DataRow("NO_COLOR=1", true, "-C", Coloured)]
    [DataRow("NO_COLOR=1,MLR_ALWAYS_COLOR=1", true, "", Record)]
    [DataRow("MLR_ALWAYS_COLOR=1", false, "", Coloured)]
    [DataRow("MLR_ALWAYS_COLOR=", false, "", Record)]
    [DataRow("MLR_ALWAYS_COLOR=1", false, "-M", Record)]
    [DataRow("MLR_KEY_COLOR=red,MLR_VALUE_COLOR=blue", false, "", Record)]
    [DataRow("MLR_KEY_COLOR=red,MLR_VALUE_COLOR=blue", true, "", "~[1;31ma~[0m=~[1;34m1~[0m\n")]
    [DataRow("MLR_KEY_COLOR=red", true, "--key-color plain", "a~[0m=1~[0m\n")]
    [DataRow("MLR_KEY_COLOR=\u001b]0;owned\u0007", true, "", Coloured, DisplayName = "a variable that is no colour is never written")]
    [DataRow("", false, "", Record)]
    [DataRow("", false, "-C", Coloured)]
    public void Run_ColourVariables_AreMlrs(string variables, bool atTerminal, string flags, string expected)
    {
        FakeMillerSystem system = Terminal(variables);
        system.OutputIsTerminal = atTerminal;

        Assert.AreEqual((0, expected, string.Empty), Run(system, Record, [.. flags.Split(' ', StringSplitOptions.RemoveEmptyEntries), "cat"]));
    }

    /// <summary>The API and the MCP server give a writer of their own: colours only when the call asks for them.</summary>
    [TestMethod]
    [DataRow("", Record)]
    [DataRow("-C", "~[1;31ma~[0m=1~[0m\n")]
    public void Run_ToAWriterOfTheCallers_IsPlainWhateverTheVariables(string flags, string expected)
    {
        FakeMillerSystem system = new() { OutputIsProcessOutput = false };
        system.Variables["MLR_ALWAYS_COLOR"] = "1";
        system.Variables["MLR_KEY_COLOR"] = "red";

        Assert.AreEqual((0, expected, string.Empty), Run(system, Record, [.. flags.Split(' ', StringSplitOptions.RemoveEmptyEntries), "cat"]));
        Assert.AreEqual((0, "{\n  \"a\": 1\n}\n", string.Empty), Run(system, Record, "-n", "put", "end{print {\"a\":1}}"));
    }

    [TestMethod]
    public void Run_DataWithEscapesAtATerminal_IsTextInsideTheColours()
    {
        const string hostile = "k\u001b[0m=\u001b[31mx\u001b]0;owned\u0007\n";

        Assert.AreEqual((0, "~[1m~[4mk^[[0m~[0m=^[[31mx^[]0;owned^G~[0m\n", string.Empty), Run(Terminal(), hostile, "cat"));
        Assert.AreEqual((0, "~[1m~[4mk^[[0m~[0m=^[[31mx^[]0;owned^G~[0m\n", string.Empty), Run(Terminal(), hostile, "-C", "cat"));
        Assert.AreEqual((0, "~[1m~[4mk~[0m~[0m=~[31mx~]0;owned\u0007~[0m\n", string.Empty), Run(Terminal(), hostile, "--pass-terminal-escapes", "cat"));
    }

    /// <summary>mlr colours these only with <c>-C</c>: they are not the records that end the chain.</summary>
    [TestMethod]
    [DataRow("tee > \"out\", $*", Record, Coloured)]
    [DataRow("emit > \"out\", $*", Record, Coloured)]
    [DataRow("print > \"out\", $*", "{\n  \"a\": 1\n}\n", "{\n  ~[1m~[4m\"a\"~[0m: 1~[0m\n}\n")]
    [DataRow("dump > \"out\", $*", "{\n  \"a\": 1\n}\n", "{\n  ~[1m~[4m\"a\"~[0m: 1~[0m\n}\n")]
    public void Run_RedirectToAFileAtATerminal_IsPlainWithoutTheFlag(string program, string plain, string coloured)
    {
        FakeMillerSystem system = Terminal();

        Assert.AreEqual((0, string.Empty, string.Empty), Run(system, Record, "put", "-q", program));
        Assert.AreEqual(plain, system.Files.Files["out"]);
        Assert.AreEqual((0, string.Empty, string.Empty), Run(system, Record, "-C", "put", "-q", program));
        Assert.AreEqual(coloured, Shown(system.Files.Files["out"]));
    }

    [TestMethod]
    [DataRow("tee > stdout, $*", Record, Coloured)]
    [DataRow("emit > stdout, $*", Record, Coloured)]
    [DataRow("print $*", "{\n  \"a\": 1\n}\n", "{\n  ~[1m~[4m\"a\"~[0m: 1~[0m\n}\n")]
    [DataRow("print $a", "1\n", "1\n")]
    [DataRow("dump $*", "{\n  \"a\": 1\n}\n", "{\n  ~[1m~[4m\"a\"~[0m: 1~[0m\n}\n")]
    [DataRow("print json_stringify($a)", "1\n", "1~[0m\n")]
    [DataRow("emit $*", Coloured, Coloured)]
    public void Run_OutputStatementsAtATerminal_ColourOnlyTheRecordsWithoutTheFlag(string program, string byDefault, string always)
    {
        Assert.AreEqual((0, byDefault, string.Empty), Run(Terminal(), Record, "put", "-q", program));
        Assert.AreEqual((0, always, string.Empty), Run(new FakeMillerSystem(), Record, "-C", "put", "-q", program));
    }

    [TestMethod]
    [DataRow("tee", "out", "out")]
    [DataRow("split -n 1", "", "split_1.dkvp")]
    public void Run_VerbThatWritesFilesAtATerminal_WritesThemPlainWithoutTheFlag(string verb, string argument, string file)
    {
        FakeMillerSystem system = Terminal();
        string[] arguments = [.. verb.Split(' '), .. argument.Split(' ', StringSplitOptions.RemoveEmptyEntries)];

        Assert.AreEqual(0, Run(system, Record, arguments).ExitCode);
        Assert.AreEqual(Record, system.Files.Files[file]);
        Assert.AreEqual(0, Run(system, Record, ["-C", .. arguments]).ExitCode);
        Assert.AreEqual(Coloured, Shown(system.Files.Files[file]));
    }

    [TestMethod]
    public void Run_InPlaceAtATerminal_WritesTheFilePlainWithoutTheFlag()
    {
        FakeMillerSystem system = Terminal();
        system.Files.Files["f"] = Record;

        Assert.AreEqual((0, Record, string.Empty), Run(system, string.Empty, "-I", "put", "tee > stdout, $*; print {}", "f"));
        Assert.AreEqual("{}\n" + Record, system.Files.Files["f"]);
        system.Files.Files["f"] = Record;
        Assert.AreEqual((0, string.Empty, string.Empty), Run(system, string.Empty, "-C", "-I", "cat", "f"));
        Assert.AreEqual(Coloured, Shown(system.Files.Files["f"]));
    }

    /// <summary>mlr reads the variables once, before any program runs.</summary>
    [TestMethod]
    public void Run_InPlaceWithAProgramThatSetsTheVariables_StaysPlain()
    {
        FakeMillerSystem system = new();
        system.Files.Files["f"] = Record;
        system.Files.Files["g"] = Record;

        Assert.AreEqual((0, string.Empty, string.Empty), Run(system, string.Empty, "-I", "put", "ENV[\"MLR_ALWAYS_COLOR\"]=\"1\"", "f", "g"));

        Assert.AreEqual(Record + Record, system.Files.Files["f"] + system.Files.Files["g"]);
    }

    /// <summary>mlr has one setting for the whole program: the last flag wins, also for the verbs before it and for the records.</summary>
    [TestMethod]
    [DataRow("a=1,b=2\n", "-C", "put", "-M", "$b=2")]
    [DataRow("~[1m~[4ma~[0m=1~[0m,~[1m~[4mb~[0m=2~[0m\n", "put", "-M", "$b=2", "then", "filter", "-C", "true")]
    [DataRow("{\n  \"x\": 1\n}\na=1\n", "put", "-C", "print {\"x\":1}", "then", "put", "-M", "")]
    [DataRow("~[1;31ma~[0m=~[1;34m1~[0m\n", "put", "-C", "--key-color", "red", "", "then", "tee", "--value-color", "blue", "out")]
    [DataRow(Coloured, "join", "-C", "-j", "a", "-f", "left")]
    [DataRow("a=1\n", "put", "-M", "", "--", "-C")]
    public void Run_ColourFlagsOfVerbs_CountForTheWholeRun(string expected, params string[] arguments)
    {
        FakeMillerSystem system = new();
        system.Files.Files["left"] = Record;

        Assert.AreEqual((0, expected, string.Empty), Run(system, Record, arguments));
    }

    [TestMethod]
    [DataRow("help verb nothing", "~[1m~[1;31mnothing~[0m\nUsage: mlr nothing ")]
    [DataRow("help function abs", "~[1m~[1;31mabs~[0m  (class=math ")]
    [DataRow("help keyword all", "~[1m~[1;31mall~[0m: used in ")]
    [DataRow("--help-color blue help keyword all", "~[1;34mall~[0m: used in ")]
    [DataRow("help dkvp-only-flags", "~[1m~[1;31mDKVP-ONLY FLAGS~[0m\nThese are flags which are applicable to DKVP format.\n\n~[1m~[1;31m--incr-key               ~[0m")]
    [DataRow("-K", "~[1m~[1;31mall~[0m: used in ")]
    [DataRow("-L", "================================================================\n~[1m~[1;31maltkv~[0m\nUsage: ")]
    [DataRow("nothing --help", "Usage: mlr nothing ")]
    public void Run_HelpAtATerminalOrAlways_ColoursTheNamesThatHeadIt(string arguments, string start)
    {
        string[] words = arguments.Split(' ');

        StringAssert.StartsWith(Run(Terminal(), string.Empty, words).Output, start);
        StringAssert.StartsWith(Run(new FakeMillerSystem(), string.Empty, ["-C", .. words]).Output, start);
        string plain = Run(new FakeMillerSystem(), string.Empty, words).Output;
        Assert.DoesNotContain("~[", plain);
        Assert.AreEqual(plain, Run(Terminal(), string.Empty, ["-M", .. words]).Output);
    }

    [TestMethod]
    [DataRow("list-verbs", "altkv\n")]
    [DataRow("list-functions", "abs\n")]
    [DataRow("list-function-classes", "")]
    [DataRow("list-keywords", "all\n")]
    [DataRow("list-separator-aliases", "ascii_esc")]
    [DataRow("list-separator-regex-aliases", "spaces")]
    public void Run_HelpListAlways_HasNoColours(string topic, string start)
    {
        (int ExitCode, string Output, string Error) answer = Run(new FakeMillerSystem(), string.Empty, "-C", "help", topic);

        StringAssert.StartsWith(answer.Output, start);
        Assert.DoesNotContain("~[", answer.Output);
        Assert.AreEqual(Run(new FakeMillerSystem(), string.Empty, "help", topic), answer);
    }

    [TestMethod]
    public void Run_HelpColorVariable_ColoursHelp() =>
        StringAssert.StartsWith(Run(Terminal("MLR_HELP_COLOR=plain"), string.Empty, "help", "keyword", "all").Output, "all~[0m: used in ");

    /// <summary>Each run reads its input only once both have their colours, and the first writes only then.</summary>
    [TestMethod]
    public async Task Run_TwoAtTheSameTime_KeepTheirOwnColours()
    {
        using Barrier bothRunning = new(2);
        Task<string> first = Start("red");
        Task<string> second = Start("blue");

        Assert.AreEqual("~[1;31ma~[0m=1~[0m,~[1;31mb~[0m={~[1;31m\"x\"~[0m: 1~[0m}~[0m\n", await first);
        Assert.AreEqual("~[1;34ma~[0m=1~[0m,~[1;34mb~[0m={~[1;34m\"x\"~[0m: 1~[0m}~[0m\n", await second);

        Task<string> Start(string colour) => Task.Factory.StartNew(
            () => RunFrom(new MeetingReader(bothRunning), "-C", "--key-color", colour, "put", "$b=json_stringify({\"x\":$a})"),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
    }

    [TestMethod]
    public void Run_AfterAColouredRunOrOneThatThrew_IsPlain()
    {
        string[] program = ["put", "-q", "print $*; emit $*; tee > stdout, $*"];
        Assert.Contains("~", RunFrom(new StringReader(Record), ["-C", .. program]));
        Assert.AreEqual("a=1\n{\n  \"a\": 1\n}\na=1\n", RunFrom(new StringReader(Record), program));

        Assert.ThrowsExactly<InvalidOperationException>(() => RunFrom(new ThrowingReader(), ["-C", .. program]));
        Assert.AreEqual("a=1\n{\n  \"a\": 1\n}\na=1\n", RunFrom(new StringReader(Record), program));
    }

    private static FakeMillerSystem Terminal(string variables = "")
    {
        FakeMillerSystem system = new() { OutputIsTerminal = true };
        foreach (string variable in variables.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = variable.Split('=', 2);
            system.Variables[parts[0]] = parts[1];
        }

        return system;
    }

    private static (int ExitCode, string Output, string Error) Run(FakeMillerSystem system, string standardInput, params string[] arguments)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, standardInput, arguments);
        return (exitCode, Shown(output), Shown(error));
    }

    private static string RunFrom(TextReader standardInput, params string[] arguments)
    {
        using StringWriter output = new();
        new MillerCommand(new FakeMillerSystem().System).Run(new SnipInvocation(arguments, standardInput, output, TextWriter.Null, CancellationToken.None));
        return Shown(output.ToString());
    }

    private static string Shown(string text) => text.Replace('\u001b', '~');

    /// <summary>Gives the record only when the other run reads too, by when both have their colours.</summary>
    private sealed class MeetingReader(Barrier bothRunning) : StringReader(Record)
    {
        private bool hasMet;

        public override int Read(char[] buffer, int index, int count)
        {
            if (!this.hasMet)
            {
                this.hasMet = true;
                Assert.IsTrue(bothRunning.SignalAndWait(TimeSpan.FromMinutes(1)));
            }

            return base.Read(buffer, index, count);
        }
    }

    private sealed class ThrowingReader() : StringReader(Record)
    {
        public override int Read(char[] buffer, int index, int count) => throw new InvalidOperationException("read");
    }
}
