using Snip.Command.Abstractions;

namespace Snip.Miller;

/// <summary>What mlr.exe makes of its arguments, through the whole command. Every expectation was measured from mlr 6.24.0.</summary>
[TestClass]
public sealed class MillerWindowsArgumentsTests
{
    [TestMethod]
    public void Run_Wildcard_ReadsEveryMatchInOrder()
    {
        FakeMillerSystem system = SystemWithTwoFiles();

        Assert.AreEqual((0, "a=1\na=2\n", string.Empty), Run(system, "cat", "?.txt"));
        Assert.AreEqual((1, string.Empty, "mlr: open no*: The system cannot find the file specified.\n"), Run(system, "cat", "no*"));
    }

    [TestMethod]
    public void Run_WildcardThatIsNoFileName_IsExpandedToo() =>
        Assert.AreEqual((1, string.Empty, "mlr: verb \"x.txt\" not found. Please use \"mlr -l\" for a list.\n"), Run(SystemWithTwoFiles(), "x*"));

    [TestMethod]
    public void Run_InPlaceWithAWildcard_RewritesTheMatchesAndNoOtherFile()
    {
        FakeMillerSystem system = SystemWithTwoFiles();
        system.Files.Files["other.csv"] = "a=3\n";

        Assert.AreEqual((0, string.Empty, string.Empty), Run(system, "-I", "put", "$b=$a*2", "?.txt"));

        Assert.AreEqual("a=1,b=2\n", system.Files.Files["x.txt"]);
        Assert.AreEqual("a=2,b=4\n", system.Files.Files["y.txt"]);
        Assert.AreEqual("a=3\n", system.Files.Files["other.csv"]);
    }

    [TestMethod]
    [DataRow("UCRT64")]
    [DataRow("x")]
    public void Run_InsideMsys_LeavesEveryArgumentAlone(string msystem)
    {
        FakeMillerSystem system = SystemWithTwoFiles();
        system.Variables["MSYSTEM"] = msystem;

        AssertPatternIsAFileName(system, system.System);
    }

    [TestMethod]
    public void Run_EmptyMsystem_CountsAsUnset()
    {
        FakeMillerSystem system = SystemWithTwoFiles();
        system.Variables["MSYSTEM"] = string.Empty;

        Assert.AreEqual((0, "a=1\na=2\n", string.Empty), Run(system, "cat", "?.txt"));
    }

    [TestMethod]
    public void Run_OutsideWindows_LeavesEveryArgumentAlone()
    {
        FakeMillerSystem system = SystemWithTwoFiles();

        AssertPatternIsAFileName(system, system.System with { Platform = "linux/amd64" });
    }

    [TestMethod]
    public void Run_OutputIsTheCallersOwn_LeavesEveryArgumentAlone()
    {
        FakeMillerSystem system = SystemWithTwoFiles();
        system.OutputIsProcessOutput = false;

        AssertPatternIsAFileName(system, system.System);
    }

    [TestMethod]
    public void Run_PartInSingleQuotes_IsOneArgumentWithTheTextTheShellRulesGive()
    {
        FakeMillerSystem system = SystemWithTwoFiles();
        system.CommandLine = "snip data put '$b = \"p  q\"' '?.txt'";

        Assert.AreEqual((0, "a=1,b=p  q\na=2,b=p  q\n", string.Empty), Run(system, "put", "'$b", "=", "p  q'", "'?.txt'"));
    }

    [TestMethod]
    public void Run_SingleQuoteWithoutItsEnd_LeavesEveryArgumentAlone()
    {
        FakeMillerSystem system = SystemWithTwoFiles();
        system.CommandLine = "snip data cat 'x ?.txt";

        Assert.AreEqual((1, string.Empty, "mlr: open ?.txt: The system cannot find the file specified.\n"), Run(system, "cat", "'x", "?.txt"));
    }

    [TestMethod]
    public void Run_CommandLineAShellCannotSplit_SaysSoAndGoesOn()
    {
        FakeMillerSystem system = SystemWithTwoFiles();
        system.Files.Files["it's"] = "a=9\n";
        system.CommandLine = "snip data cat it's";

        Assert.AreEqual((0, "a=9\n", "mlr: internal error: could not parse Windows raw command line: Unterminated single-quoted string\n"), Run(system, "cat", "it's"));
    }

    [TestMethod]
    public void Run_SingleQuotedArgumentTheShellRulesDoNotReach_EndsAsMlrsPanic()
    {
        FakeMillerSystem system = SystemWithTwoFiles();
        system.CommandLine = @"snip data cat a\ b 'x.txt'";

        Assert.AreEqual((2, string.Empty, "panic: runtime error: index out of range [4] with length 4\n"), Run(system, "cat", @"a\", "b", "'x.txt'"));
    }

    private static FakeMillerSystem SystemWithTwoFiles()
    {
        FakeMillerSystem system = new();
        system.Files.Files["x.txt"] = "a=1\n";
        system.Files.Files["y.txt"] = "a=2\n";
        system.Files.Folders["."] = ["y.txt", "x.txt", "other.csv"];
        return system;
    }

    private static (int ExitCode, string Output, string Error) Run(FakeMillerSystem system, params string[] arguments) =>
        FakeMillerSystem.RunWith(system, string.Empty, arguments);

    private static void AssertPatternIsAFileName(FakeMillerSystem system, MillerSystem surroundings)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        SnipInvocation invocation = new(["cat", "?.txt"], TextReader.Null, output, error, CancellationToken.None);

        Assert.AreEqual(1, new MillerCommand(surroundings, system.PortedVerbs).Run(invocation));

        Assert.AreEqual("mlr: open ?.txt: The system cannot find the file specified.\n", error.ToString());
        Assert.IsEmpty(system.Files.ListedFolders);
    }
}
