using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep.Options.UnitTests.Flags;

[TestClass]
public sealed class RipgrepConfigFileTests
{
    private static RipgrepParseResult Parse(string configText, params string[] arguments) =>
        RipgrepCommandLineParser.Parse(arguments, "rg.conf", new FakeRipgrepConfigFileReader(new Dictionary<string, string> { ["rg.conf"] = configText }));

    [TestMethod]
    public void Parse_ConfigFile_ItsLinesAreReadBeforeTheCommandLine()
    {
        RipgrepParseResult result = Parse("--fixed-strings\n--max-count=1\n", "-m", "5", "hel.o");

        Assert.IsTrue(result.Settings!.FixedStrings);
        Assert.AreEqual(5UL, result.Settings.MaxCount);
        Assert.AreEqual("hel.o", result.Settings.Pattern);
        Assert.AreEqual(0, result.Messages.Count);
    }

    [TestMethod]
    public void Parse_ConfigFile_SkipsBlankAndCommentLinesAndTrimsEachLine()
    {
        RipgrepParseResult result = Parse("# comment\r\n\r\n  -A\r\n  1  \r\n  # indented comment\r\n-B1\r\n", "d");

        Assert.AreEqual(1UL, result.Settings!.AfterContext);
        Assert.AreEqual(1UL, result.Settings.BeforeContext);
        Assert.AreEqual("d", result.Settings.Pattern);
        Assert.AreEqual("[]", RipgrepSettingDescriber.Describe(result.Settings, nameof(RipgrepSettings.PathSources)));
    }

    [TestMethod]
    public void Parse_ConfigFileHoldingThePattern_TakesItAsThePattern()
    {
        RipgrepParseResult result = Parse("d\n", "f.txt");

        Assert.AreEqual("d", result.Settings!.Pattern);
        Assert.AreEqual("[Path:f.txt]", RipgrepSettingDescriber.Describe(result.Settings, nameof(RipgrepSettings.PathSources)));
    }

    [TestMethod]
    public void Parse_ConfigFileWithAnUnknownFlag_ReportsIt()
    {
        RipgrepParseResult result = Parse("--nope\n", "d");

        Assert.AreEqual("rg: unrecognized flag --nope", result.Error);
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    [DataRow("--no-ignore", "--ignore-vcs", "False")]
    [DataRow("--ignore-vcs", "--no-ignore", "True")]
    [DataRow("-u", "--ignore", "False")]
    [DataRow("--ignore\n--no-config", "-u", "True")]
    [DataRow("--no-ignore", "--no-config", "False")]
    public void Parse_NoIgnoreInTheConfigFile_IsUndoneByTheCommandLine(string configText, string argument, string noIgnoreVcs)
    {
        RipgrepParseResult result = Parse(configText + "\n", argument, "d");

        Assert.AreEqual(noIgnoreVcs, RipgrepSettingDescriber.Describe(result.Settings!, nameof(RipgrepSettings.NoIgnoreVcs)));
    }

    [TestMethod]
    public void Parse_NoConfig_IgnoresTheFile()
    {
        FakeRipgrepConfigFileReader reader = new(new Dictionary<string, string> { ["rg.conf"] = "--fixed-strings\n" });

        RipgrepParseResult result = RipgrepCommandLineParser.Parse(["--no-config", "d"], "rg.conf", reader);

        Assert.IsFalse(result.Settings!.FixedStrings);
        Assert.AreEqual(0, reader.ReadPaths.Count);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void Parse_NoConfigPath_ReadsNoFile(string? configPath)
    {
        FakeRipgrepConfigFileReader reader = new(new Dictionary<string, string>());

        RipgrepParseResult result = RipgrepCommandLineParser.Parse(["d"], configPath, reader);

        Assert.AreEqual("d", result.Settings!.Pattern);
        Assert.AreEqual(0, reader.ReadPaths.Count);
    }

    [TestMethod]
    public void Parse_MissingConfigFile_ReportsItAndTheParseGoesOn()
    {
        RipgrepParseResult result = RipgrepCommandLineParser.Parse(["-i", "d"], "nosuch", FakeRipgrepConfigFileReader.Empty);

        CollectionAssert.AreEqual(
            new[] { "rg: failed to read the file specified in RIPGREP_CONFIG_PATH: nosuch: " + FakeRipgrepConfigFileReader.MissingFileError },
            result.Messages.ToArray());
        Assert.IsNull(result.Error);
        Assert.AreEqual(RipgrepCaseMode.Insensitive, result.Settings!.CaseMode);
        Assert.AreEqual("d", result.Settings.Pattern);
    }

    [TestMethod]
    public void Parse_MissingConfigFileAndNoPattern_KeepsTheMessageBesideTheError()
    {
        RipgrepParseResult result = RipgrepCommandLineParser.Parse([], "nosuch", FakeRipgrepConfigFileReader.Empty);

        Assert.AreEqual(1, result.Messages.Count);
        Assert.AreEqual("rg: ripgrep requires at least one pattern to execute a search", result.Error);
    }

    [TestMethod]
    public void Parse_Config_TellsWhatBecameOfTheFile()
    {
        RipgrepConfigStage? read = Parse("--trace\n-i\n", "--debug", "d").Config;
        RipgrepConfigStage? turnedOff = Parse("-i\n", "--no-config", "d").Config;
        RipgrepConfigStage? missing = RipgrepCommandLineParser.Parse(["d"], "nosuch", FakeRipgrepConfigFileReader.Empty).Config;

        CollectionAssert.AreEqual(new[] { "--trace", "-i" }, read!.Arguments!.ToArray());
        Assert.AreEqual((RipgrepLogLevel.Debug, false), (read.LogLevel, read.IsTurnedOff));
        Assert.AreEqual(new RipgrepConfigStage(RipgrepLogLevel.None, true, null), turnedOff);
        Assert.AreEqual(new RipgrepConfigStage(RipgrepLogLevel.None, false, null), missing);
        Assert.IsNotNull(Parse("--nope\n", "d").Config);
        Assert.IsNull(Parse("-i\n", "--nope").Config);
        Assert.IsNull(Parse("-i\n", "--version").Config);
    }

    [TestMethod]
    public void Parse_NoPattern_KeepsTheOtherSettings()
    {
        RipgrepParseResult result = Parse("--debug\n");

        Assert.IsNull(result.Settings);
        Assert.AreEqual(RipgrepLogLevel.Debug, result.SettingsWithoutPattern!.LogLevel);
        Assert.IsNull(Parse("--debug\n", "d").SettingsWithoutPattern);
    }
}
