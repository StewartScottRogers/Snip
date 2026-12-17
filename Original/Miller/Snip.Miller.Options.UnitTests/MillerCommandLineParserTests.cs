namespace Snip.Miller.Options;

[TestClass]
public sealed class MillerCommandLineParserTests
{
    private static MillerCommandLine Parse(FakeMillerSeams seams, params string[] arguments)
        => MillerCommandLineParser.Parse(arguments, seams.Seams);

    private static MillerCommandLine Parse(params string[] arguments)
        => Parse(new FakeMillerSeams(), arguments);

    private static string Describe(MillerCommandLine commandLine)
        => string.Join(" then ", commandLine.Verbs.Select(verb => string.Join(' ', verb.Arguments.Prepend(verb.Name))))
            + " | " + string.Join(' ', commandLine.Options.FileNames);

    [TestMethod]
    public void Parse_VerbChain_SplitsOnThenAndTakesFilesAfterLastVerb()
    {
        MillerCommandLine commandLine = Parse("--icsv", "--opprint", "head", "-n", "1", "then", "put", "$c=$a+$b", "+", "sort", "-f", "a", "in.csv", "more.csv");

        Assert.AreEqual(MillerCommandLineOutcome.Run, commandLine.Outcome);
        Assert.AreEqual("head -n 1 then put $c=$a+$b then sort -f | a in.csv more.csv", Describe(commandLine));
        Assert.AreEqual("csv", commandLine.Options.Reader.InputFileFormat);
        Assert.AreEqual("pprint", commandLine.Options.Writer.OutputFileFormat);
    }

    [TestMethod]
    public void Parse_BundledAndEqualsFlags_AreSplit()
    {
        MillerCommandLine commandLine = Parse("--ifs=semicolon", "-n", "head", "-n4", "x");

        Assert.AreEqual(";", commandLine.Options.Reader.Ifs);
        Assert.AreEqual("head -n 4 | ", Describe(commandLine));
        Assert.IsTrue(commandLine.Options.NoInput);
    }

    [TestMethod]
    public void Parse_NoVerb_DefaultsToCat()
    {
        MillerCommandLine commandLine = Parse("-n");
        MillerCommandLine doubleDash = Parse("--", "--icsv", "cat");

        Assert.AreEqual("cat | ", Describe(commandLine));
        Assert.AreEqual("cat | ", Describe(doubleDash));
    }

    [TestMethod]
    public void Parse_FromAndMfrom_ComeBeforeTrailingFiles()
    {
        MillerCommandLine commandLine = Parse("--from", "a", "--mfrom", "b", "c", "--", "cat", "d");

        CollectionAssert.AreEqual(new[] { "a", "b", "c", "d" }, commandLine.Options.FileNames);
    }

    [TestMethod]
    public void Parse_NoInputFromFirstVerbOrFlag_DropsFiles()
    {
        MillerCommandLine seqgen = Parse("seqgen", "then", "cat", "in.csv");
        MillerCommandLine noInput = Parse("-n", "--from", "a", "cat", "in.csv");

        Assert.IsTrue(seqgen.Options.NoInput);
        Assert.IsEmpty(seqgen.Options.FileNames);
        Assert.IsEmpty(noInput.Options.FileNames);
    }

    [TestMethod]
    public void Parse_InPlaceWithoutFiles_GivesUpstreamError()
    {
        Assert.AreEqual("mlr: -I option (in-place operation) requires input files.", Parse("-I", "cat").ErrorMessage);
        Assert.AreEqual("mlr: -I option (in-place operation) requires input files.", Parse("-nI", "cat", "x").ErrorMessage);
        Assert.AreEqual(MillerCommandLineOutcome.Run, Parse("-I", "cat", "x").Outcome);
    }

    [TestMethod]
    public void Parse_Errors_GiveUpstreamMessages()
    {
        Assert.AreEqual("mlr: option \"--nosuchflag\" not recognized. Please run \"mlr --help\" for usage information.", Parse("--nosuchflag", "cat").ErrorMessage);
        Assert.AreEqual("mlr: 'then' must have a verb after it.", Parse("--icsv", "head", "-n", "1", "then").ErrorMessage);
        Assert.AreEqual("mlr: verb \"nosuchverb\" not found. Please use \"mlr -l\" for a list.", Parse("nosuchverb", "in.csv").ErrorMessage);
        Assert.AreEqual("mlr: verb \"nosuch\" not found. Please use \"mlr -l\" for a list.", Parse("cat", "then", "nosuch").ErrorMessage);
        Assert.AreEqual("mlr bad: option \"-q\" not recognized", Parse("bad", "-q").ErrorMessage);
        Assert.AreEqual(1, Parse("bad").ExitCode);
        Assert.AreEqual("mlr: option \"--ifs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.", Parse("--icsv", "--ifs").ErrorMessage);
    }

    [TestMethod]
    public void Parse_NoArguments_AsksForUsage()
    {
        MillerCommandLine commandLine = Parse();

        Assert.AreEqual(MillerCommandLineOutcome.Usage, commandLine.Outcome);
        Assert.AreEqual(1, commandLine.ExitCode);
    }

    [TestMethod]
    [DataRow("--version")]
    [DataRow("--bare-version")]
    [DataRow("--help")]
    [DataRow("-l")]
    [DataRow("--list-color-codes")]
    public void Parse_InformationFlag_AsksForIt(string flag)
    {
        MillerCommandLine commandLine = Parse("--icsv", flag, "--nosuchflag");

        Assert.AreEqual(MillerCommandLineOutcome.Information, commandLine.Outcome);
        Assert.AreEqual(flag, commandLine.Request);
        Assert.AreEqual(0, commandLine.ExitCode);
    }

    [TestMethod]
    public void Parse_Terminal_KeepsItsArgumentsAndAppliesFlags()
    {
        MillerCommandLine commandLine = Parse("--icsv", "help", "verb", "head");

        Assert.AreEqual(MillerCommandLineOutcome.Terminal, commandLine.Outcome);
        CollectionAssert.AreEqual(new[] { "help", "verb", "head" }, commandLine.TerminalArguments.ToArray());
        Assert.AreEqual("csv", commandLine.Options.Reader.InputFileFormat);
    }

    [TestMethod]
    public void Parse_VerbHelp_ExitsWithItsCode()
    {
        MillerCommandLine commandLine = Parse("helpme");

        Assert.AreEqual(MillerCommandLineOutcome.VerbExited, commandLine.Outcome);
        Assert.AreEqual(0, commandLine.ExitCode);
    }

    [TestMethod]
    public void Parse_Environment_SetsFloatFormatAndDataErrors()
    {
        FakeMillerSeams seams = new();
        seams.Environment["MLR_OFMT"] = "%.3f";
        seams.Environment["MLR_FAIL_ON_DATA_ERROR"] = "1";

        MillerCommandLine commandLine = Parse(seams, "cat");

        Assert.AreEqual("%.3f", commandLine.Options.Writer.FloatOutputFormat);
        Assert.IsTrue(commandLine.Options.Writer.FailOnDataError);
    }

    [TestMethod]
    public void Parse_ArgumentFile_ExpandsWordsBeforeTheRest()
    {
        FakeMillerSeams seams = new();
        seams.Files["args"] = "#!/usr/bin/env mlr -s\n--icsv --ojson # comment\nhead -n 1\n";

        MillerCommandLine commandLine = Parse(seams, "-s", "args", "in.csv");

        Assert.AreEqual("json", commandLine.Options.Writer.OutputFileFormat);
        Assert.AreEqual("head -n 1 -- | in.csv", Describe(commandLine));
    }

    [TestMethod]
    public void Parse_ArgumentFileErrors_GiveUpstreamMessages()
    {
        FakeMillerSeams seams = new();
        seams.Files["bad"] = "'open";

        Assert.AreEqual("mlr: -s flag requires a filename after it", Parse("-s").ErrorMessage);
        Assert.AreEqual("mlr: cannot read nosuch: open nosuch: no such file or directory", Parse("-s", "nosuch").ErrorMessage);
        Assert.AreEqual("mlr: cannot parse bad: Unterminated single-quoted string", Parse(seams, "-s", "bad").ErrorMessage);
    }

    [TestMethod]
    public void Parse_SFlagNotFirst_SkipsItsArgument()
    {
        MillerCommandLine commandLine = Parse("--icsv", "-s", "x", "cat");

        Assert.AreEqual("cat | ", Describe(commandLine));
    }
}
