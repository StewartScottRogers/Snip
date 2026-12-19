using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>snip view's identity, its command-line errors and the parts of bat it does not do yet. The rows of Bat.md's
/// measurement tables are in the other parts of this class; every expected byte was measured with the pinned bat 0.27.0.</summary>
[TestClass]
public sealed partial class BatCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream_AndIsPorted()
    {
        BatCommand command = new();

        Assert.AreEqual("view", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("bat", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/sharkdp/bat"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
    }

    [TestMethod]
    public void AiHelp_DescribesTheOptionsAndExitCodes()
    {
        string help = new BatCommand().AiHelp;

        StringAssert.StartsWith(help, "## snip view (bat 0.27.0)");
        foreach (string option in new[] { "--show-all", "--number", "--decorations", "--style", "--line-range", "--squeeze-blank", "--list-languages", "--completion", "--color=always", "Exit codes:" })
        {
            StringAssert.Contains(help, option);
        }
    }

    [TestMethod]
    public void Run_NullInvocation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new BatCommand().Run(null!));
    }

    [TestMethod]
    public void Run_UnknownOption_PrintsClapsErrorAndExitsTwo()
    {
        BatRunResult result = new BatTestSystem().Run("--bogus");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(string.Empty, result.Output);
        StringAssert.StartsWith(result.Error, "error: unexpected argument '--bogus' found\n\n  tip: to pass '--bogus' as a value, use '-- --bogus'\n\nUsage: " + BatCommand.ProgramName + " [OPTIONS] [FILE]...\n");
    }

    [TestMethod]
    public void Run_BadWrapValue_PrintsClapsPossibleValuesAndExitsTwo()
    {
        BatRunResult result = new BatTestSystem().Run("--wrap", "bad", "a.txt");

        Assert.AreEqual(2, result.ExitCode);
        StringAssert.StartsWith(result.Error, "error: invalid value 'bad' for '--wrap <mode>'\n  [possible values: auto, never, character, word]\n");
    }

    [TestMethod]
    public void Run_BadStyleValue_PrintsUnknownStyleAndExitsTwo()
    {
        BatRunResult result = new BatTestSystem().Run("--style", "bad", "a.txt");

        Assert.AreEqual(2, result.ExitCode);
        StringAssert.StartsWith(result.Error, "error: invalid value 'bad' for '--style <components>': Unknown style 'bad'\n");
    }

    [TestMethod]
    public void Run_CacheSubcommand_IsNotYetPorted()
    {
        BatRunResult result = new BatTestSystem().Run("cache", "--clear");

        Assert.AreEqual(new BatRunResult(2, string.Empty, "snip view: the cache subcommand is not yet ported from bat.\n"), result);
    }

    [TestMethod]
    [DataRow("-f")]
    [DataRow("--color=always")]
    public void Run_ColourOutput_IsNotYetPorted(string option)
    {
        BatRunResult result = new BatTestSystem().Run(option, "a.txt");

        Assert.AreEqual(new BatRunResult(2, string.Empty, "snip view: colour output (-f, --color=always) is not yet ported from bat.\n"), result);
    }

    [TestMethod]
    public void Run_HelpInColour_IsNotYetPorted()
    {
        BatRunResult result = new BatTestSystem().Run("--color=always", "--help");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual("snip view: colour output (-f, --color=always) is not yet ported from bat.\n", result.Error);
    }

    [TestMethod]
    public void Run_PagingAlways_IsNotYetPorted()
    {
        BatRunResult result = new BatTestSystem().Run("--paging=always", "a.txt");

        Assert.AreEqual(new BatRunResult(2, string.Empty, "snip view: the pager (--paging=always) is not yet ported from bat.\n"), result);
    }

    [TestMethod]
    public void Run_PagingAlwaysThenPlainTwice_PagesNothing()
    {
        BatRunResult result = new BatTestSystem().Run("--paging=always", "-pp", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow("--diagnostic", "--diagnostic")]
    [DataRow("--acknowledgements", "--acknowledgements")]
    [DataRow("--generate-config-file", "--generate-config-file")]
    [DataRow("-L --decorations=always", "--list-languages with decorations")]
    public void Run_InformationOptionNotYetPorted_ExitsTwo(string arguments, string feature)
    {
        BatRunResult result = new BatTestSystem().Run(arguments.Split(' '));

        Assert.AreEqual(new BatRunResult(2, string.Empty, $"snip view: {feature} is not yet ported from bat.\n"), result);
    }

    [TestMethod]
    public void Run_RealDiskAndEnvironment_PrintsATemporaryFile()
    {
        string directory = Directory.CreateTempSubdirectory("snip-view-").FullName;
        try
        {
            string file = Path.Combine(directory, "a.txt");
            File.WriteAllText(file, "a\nb\n");
            using StringWriter output = new();
            using StringWriter error = new();

            int exitCode = new BatCommand().Run(new SnipInvocation(["--no-config", "--decorations=always", "--style=numbers,changes", file], TextReader.Null, output, error, CancellationToken.None));

            Assert.AreEqual(0, exitCode);
            Assert.AreEqual("   1 a\n   2 b\n", output.ToString());
            Assert.AreEqual(string.Empty, error.ToString());
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
