using System.Globalization;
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
    public void Run_CacheBuildWithAcknowledgements_IsNotYetPorted()
    {
        BatRunResult result = new BatTestSystem().Run("cache", "--build", "--acknowledgements");

        Assert.AreEqual(new BatRunResult(2, string.Empty, "snip view: cache --build --acknowledgements is not yet ported from bat.\n"), result);
    }

    [TestMethod]
    [DataRow("cache", "I am cache\n", DisplayName = "cache")]
    [DataRow("cache cache", "I am cache\nI am cache\n", DisplayName = "cache cache")]
    [DataRow("cache -n", "   1 I am cache\n", DisplayName = "cache -n")]
    public void Run_CacheWithAFileNamedCache_PrintsTheFile(string arguments, string expected)
    {
        BatTestSystem system = new();
        system.Files["cache"] = "I am cache\n"u8.ToArray();

        Assert.AreEqual(new BatRunResult(0, expected, string.Empty), system.Run(arguments.Split(' ')));
    }

    [TestMethod]
    [DataRow("--clear", "  tip: a similar argument exists: '--color'\n\nUsage: {0} --color <when> <FILE>...\n")]
    [DataRow("--build", "  tip: to pass '--build' as a value, use '-- --build'\n\nUsage: {0} <FILE>...\n")]
    public void Run_CacheOptionWithAFileNamedCache_IsUnexpectedAndLeavesTheCache(string option, string rest)
    {
        BatTestSystem system = new();
        system.Files["cache"] = "I am cache\n"u8.ToArray();
        string error = $"error: unexpected argument '{option}' found\n\n" + string.Format(CultureInfo.InvariantCulture, rest, BatCommand.ProgramName);

        BatRunResult result = system.Run("cache", option);

        Assert.AreEqual(new BatRunResult(2, string.Empty, error), result);
    }

    [TestMethod]
    public void Run_CacheWithAFolderNamedCache_ReportsReadingIt()
    {
        BatSystem system = new BatTestSystem().ToSystem() with { Files = new FolderNamedCache() };
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new BatCommand(system).Run(new SnipInvocation(["cache"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual((1, string.Empty, BatRunResult.ErrorPrefix + "'cache': Access is denied. (os error 5)\n"), (exitCode, output.ToString(), error.ToString()));
    }

    [TestMethod]
    public void Run_CacheClearWithAFolderNamedCache_IsUnexpected()
    {
        BatSystem system = new BatTestSystem().ToSystem() with { Files = new FolderNamedCache() };
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new BatCommand(system).Run(new SnipInvocation(["cache", "--clear"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual((2, string.Empty), (exitCode, output.ToString()));
        StringAssert.StartsWith(error.ToString(), "error: unexpected argument '--clear' found\n");
    }

    [TestMethod]
    [DataRow(false, true, DisplayName = "no entry named cache")]
    [DataRow(true, false, DisplayName = "an entry named cache")]
    public void Run_LongHelp_NotesTheCacheSubcommandOnlyWhereThereIsOne(bool entry, bool noted)
    {
        BatTestSystem system = new();
        if (entry)
        {
            system.Files["cache"] = [];
        }

        BatRunResult result = system.Run("--paging=never", "--help");

        Assert.AreEqual(noted, result.Output.Contains("You can use 'bat cache'", StringComparison.Ordinal));
        StringAssert.EndsWith(result.Output, noted ? "for more\ninformation\n" : "  -V, --version\n          Print version\n");
    }

    private sealed class FolderNamedCache : IBatFiles
    {
        public BatFileContents Read(string path) => new(null, $"'{path}': Access is denied. (os error 5)");

        public long? Size(string path) => null;

        public bool Exists(string path) => path == "cache";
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
