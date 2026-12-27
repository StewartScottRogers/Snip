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
    public void Parse_UnknownNames_AreNamedApartFromTheMessage()
    {
        MillerCommandLine flag = Parse("--nosuchflag", "cat");
        MillerCommandLine verb = Parse("cat", "then", "nosuch");

        Assert.AreEqual(("--nosuchflag", null, null, "nosuch"), (flag.UnknownFlag, flag.UnknownVerb, verb.UnknownFlag, verb.UnknownVerb));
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
        Assert.AreEqual("csv", commandLine.Options.Reader.InputFileFormat, "the options of the flags before it");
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
        Assert.AreEqual("head -n 1 | in.csv", Describe(commandLine));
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

    // Each case below was measured from the pinned mlr 6.24.0 on 2026-12-18 (BL-235).

    [TestMethod]
    public void Parse_PlusIsThen_AndAWordAfterTheChainStartsTheFileNames()
    {
        // mlr --icsv head -n 1 + cat in.csv gives a=1,b=2; mlr --icsv cat in.csv -n opens "-n".
        MillerCommandLine plus = Parse("--icsv", "head", "-n", "1", "+", "cat", "in.csv");
        MillerCommandLine dashFile = Parse("--icsv", "cat", "in.csv", "-n", "then", "head");

        Assert.AreEqual("head -n 1 then cat | in.csv", Describe(plus));
        Assert.AreEqual("cat | in.csv -n then head", Describe(dashFile));
        Assert.IsFalse(dashFile.Options.NoInput);
    }

    [TestMethod]
    public void Parse_MainFlagsAfterDoubleDash_FollowTheChainAndThenCarriesItOn()
    {
        // mlr --icsv head -n 1 -- --ojson in.csv gives JSON; mlr --icsv cat -- --ojsonl -- then head -n 1 in.csv gives JSON Lines.
        MillerCommandLine after = Parse("--icsv", "head", "-n", "1", "--", "--ojson", "in.csv");
        MillerCommandLine resumed = Parse("--icsv", "cat", "--", "--ojsonl", "--", "then", "head", "-n", "1", "in.csv");
        MillerCommandLine doubled = Parse("--icsv", "cat", "--", "--", "in.csv");

        Assert.AreEqual("head -n 1 | in.csv", Describe(after));
        Assert.AreEqual("json", after.Options.Writer.OutputFileFormat);
        Assert.AreEqual("cat then head -n 1 | in.csv", Describe(resumed));
        Assert.AreEqual("jsonl", resumed.Options.Writer.OutputFileFormat);
        Assert.AreEqual("cat | in.csv", Describe(doubled));
        Assert.AreEqual(
            "mlr: option \"--nosuch\" not recognized. Please run \"mlr --help\" for usage information.",
            Parse("--icsv", "cat", "--", "--nosuch", "in.csv").ErrorMessage);
    }

    [TestMethod]
    public void Parse_ThenErrors_GiveUpstreamMessages()
    {
        // mlr --icsv head -n 1 + ; mlr --icsv cat then then cat in.csv ; mlr --icsv cat then help ; mlr --icsv head -n 1 then -- cat in.csv
        Assert.AreEqual("mlr: 'then' must have a verb after it.", Parse("--icsv", "head", "-n", "1", "+").ErrorMessage);
        Assert.AreEqual("mlr: verb \"then\" not found. Please use \"mlr -l\" for a list.", Parse("--icsv", "cat", "then", "then", "cat", "in.csv").ErrorMessage);
        Assert.AreEqual("mlr: verb \"help\" not found. Please use \"mlr -l\" for a list.", Parse("--icsv", "cat", "then", "help").ErrorMessage);
        Assert.AreEqual("mlr: verb \"--\" not found. Please use \"mlr -l\" for a list.", Parse("--icsv", "head", "-n", "1", "then", "--", "cat", "in.csv").ErrorMessage);
        Assert.AreEqual("mlr: verb \"in.csv\" not found. Please use \"mlr -l\" for a list.", Parse("--c2p", "in.csv").ErrorMessage);
        Assert.AreEqual(1, Parse("--icsv", "cat", "then").ExitCode);
    }

    [TestMethod]
    public void Parse_UnknownShortFlag_GivesUpstreamMessage()
    {
        // mlr -q cat
        MillerCommandLine commandLine = Parse("-q", "cat");

        Assert.AreEqual(MillerCommandLineOutcome.Error, commandLine.Outcome);
        Assert.AreEqual("mlr: option \"-q\" not recognized. Please run \"mlr --help\" for usage information.", commandLine.ErrorMessage);
        Assert.AreEqual(1, commandLine.ExitCode);
    }

    [TestMethod]
    public void Parse_NoArguments_CarriesTheMainUsageForStandardError()
    {
        // mlr (no arguments) writes this to stderr, with one final newline, and exits 1; mlr --help writes the same to stdout.
        MillerCommandLine commandLine = Parse();

        Assert.AreEqual(MillerCommandLine.MainUsage, commandLine.ErrorMessage);
        StringAssert.StartsWith(commandLine.ErrorMessage, "Usage: mlr [flags] [verb] [verb-dependent options ...] {zero or more file names}\n\nIf no verb is given");
        StringAssert.EndsWith(commandLine.ErrorMessage, "Please see 'mlr help topics' for more information.\nPlease also see https://miller.readthedocs.io");
        Assert.AreEqual(13, commandLine.ErrorMessage.Split('\n').Length);
    }

    [TestMethod]
    public void Parse_OnlyFlagsOrDoubleDash_RunCat()
    {
        // mlr --icsv reads standard input through cat; so do mlr -- and mlr --icsv -s (an -s not first skips past the end).
        Assert.AreEqual("cat | ", Describe(Parse("--icsv")));
        Assert.AreEqual("cat | ", Describe(Parse("--")));
        Assert.AreEqual("cat | ", Describe(Parse("--icsv", "-s")));
        Assert.AreEqual("cat | in.csv", Describe(Parse("--icsv", "-s", "nosuchfile", "cat", "in.csv")));
    }

    [TestMethod]
    public void Parse_From_AddsEachFileBeforeTheTrailingOnes()
    {
        // mlr --icsv --from in.csv --from in2.csv cat ; mlr --icsv --from in.csv cat in2.csv
        CollectionAssert.AreEqual(new[] { "in.csv", "in2.csv" }, Parse("--icsv", "--from", "in.csv", "--from", "in2.csv", "cat").Options.FileNames);
        CollectionAssert.AreEqual(new[] { "in.csv", "in2.csv" }, Parse("--icsv", "--from", "in.csv", "cat", "in2.csv").Options.FileNames);
        CollectionAssert.AreEqual(new[] { "in.csv" }, Parse("--icsv", "--from", "in.csv").Options.FileNames);
        Assert.AreEqual("mlr: option \"--from\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.", Parse("--icsv", "--from").ErrorMessage);
    }

    [TestMethod]
    public void Parse_Mfrom_TakesFilesUpToDoubleDash()
    {
        // mlr --icsv --mfrom in.csv in2.csv -- cat ; mlr --icsv --mfrom in.csv -- --ojson cat in2.csv ; mlr --icsv --mfrom --
        MillerCommandLine commandLine = Parse("--icsv", "--mfrom", "in.csv", "in2.csv", "--", "cat");
        MillerCommandLine flagsAfter = Parse("--icsv", "--mfrom", "in.csv", "--", "--ojson", "cat", "in2.csv");

        CollectionAssert.AreEqual(new[] { "in.csv", "in2.csv" }, commandLine.Options.FileNames);
        CollectionAssert.AreEqual(new[] { "in.csv", "in2.csv" }, flagsAfter.Options.FileNames);
        Assert.AreEqual("json", flagsAfter.Options.Writer.OutputFileFormat);
        Assert.IsEmpty(Parse("--icsv", "--mfrom", "--").Options.FileNames);
        Assert.AreEqual("mlr: \"--mfrom\" must be terminated by \"--\".", Parse("--icsv", "--mfrom", "in.csv", "in2.csv").ErrorMessage);
        Assert.AreEqual("mlr: option \"--mfrom\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.", Parse("--icsv", "--mfrom").ErrorMessage);
    }

    [TestMethod]
    public void Parse_NoInput_DropsEveryFileWhereverItCameFrom()
    {
        // mlr -n --icsv cat in.csv ; mlr --icsv --from in.csv -n cat ; mlr -n (all print nothing, exit 0)
        Assert.IsEmpty(Parse("-n", "--icsv", "cat", "in.csv").Options.FileNames);
        Assert.IsEmpty(Parse("--icsv", "--from", "in.csv", "-n", "cat").Options.FileNames);
        Assert.IsEmpty(Parse("--icsv", "--mfrom", "a", "--", "cat", "--", "-n", "b").Options.FileNames);
        Assert.IsTrue(Parse("--icsv", "cat", "--", "-n").Options.NoInput);
    }

    [TestMethod]
    public void Parse_Files_ReadsOneNamePerCompleteLine()
    {
        // --files list: one name per newline-ended line, before the trailing files; a last line with
        // no newline is dropped, an empty line is the file "" (open : ...) and a carriage return stays.
        FakeMillerSeams seams = new();
        seams.Files["list.txt"] = "in.csv\nin2.csv\n";
        seams.Files["list2.txt"] = "in.csv\nin2.csv";
        seams.Files["list3.txt"] = "in.csv\n\nin2.csv\n";
        seams.Files["list4.txt"] = "in.csv\r\n";

        CollectionAssert.AreEqual(new[] { "in.csv", "in2.csv", "in.csv" }, Parse(seams, "--icsv", "--files", "list.txt", "cat", "in.csv").Options.FileNames);
        CollectionAssert.AreEqual(new[] { "in.csv" }, Parse(seams, "--icsv", "--files", "list2.txt", "cat").Options.FileNames);
        CollectionAssert.AreEqual(new[] { "in.csv", "", "in2.csv" }, Parse(seams, "--icsv", "--files", "list3.txt", "cat").Options.FileNames);
        CollectionAssert.AreEqual(new[] { "in.csv\r" }, Parse(seams, "--icsv", "--files", "list4.txt", "cat").Options.FileNames);
    }

    [TestMethod]
    public void Parse_FilesErrors_GiveUpstreamMessages()
    {
        // mlr --icsv --files nosuch.txt cat (the OS text comes from the file reader) ; mlr --icsv --files
        Assert.AreEqual("mlr: open nosuch.txt: no such file or directory", Parse("--icsv", "--files", "nosuch.txt", "cat").ErrorMessage);
        Assert.AreEqual("mlr: option \"--files\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.", Parse("--icsv", "--files").ErrorMessage);
    }

    [TestMethod]
    public void Parse_ArgumentFile_EndsItsWordsWithDoubleDashSoTheChainCanGoOn()
    {
        // args3 = "--icsv --ojsonl\nhead -n 2\n": mlr -s args3 then sort -nr a in.csv sorts the two records, so the chain goes on past the file's words.
        FakeMillerSeams seams = new();
        seams.Files["args3"] = "--icsv --ojsonl\nhead -n 2\n";
        seams.Files["args4"] = "--icsv --ojsonl\n";
        seams.Files["q4"] = "";
        seams.Files["q5"] = "#!/bin/mlr -s\n";

        MillerCommandLine chained = Parse(seams, "-s", "args3", "then", "head", "in.csv");
        MillerCommandLine flagsOnly = Parse(seams, "-s", "args4", "-n", "head", "-n", "1", "in.csv");

        Assert.AreEqual("head -n 2 then head | in.csv", Describe(chained));
        Assert.AreEqual("jsonl", chained.Options.Writer.OutputFileFormat);
        Assert.IsEmpty(flagsOnly.Options.FileNames);
        Assert.AreEqual("mlr: 'then' must have a verb after it.", Parse(seams, "-s", "args3", "then").ErrorMessage);
        Assert.AreEqual("cat | in.csv", Describe(Parse(seams, "-s", "q4", "--icsv", "cat", "in.csv")));
        Assert.AreEqual("cat | in.csv", Describe(Parse(seams, "-s", "q5", "--icsv", "cat", "in.csv")));
    }

    [TestMethod]
    public void Parse_ArgumentFileQuoting_FollowsShellWords()
    {
        // q6 = "--icsv --ojson \"head\" -n 1 # x \"y": -s strips the comment, --s-no-comment-strip does not.
        FakeMillerSeams seams = new();
        seams.Files["q6"] = "--icsv --ojson \"head\" -n 1 # x \"y\n";
        seams.Files["q2"] = "\"open";
        seams.Files["q3"] = "abc\\";

        Assert.AreEqual("head -n 1 | in.csv", Describe(Parse(seams, "-s", "q6", "in.csv")));
        Assert.AreEqual("mlr: cannot parse q6: Unterminated double-quoted string", Parse(seams, "--s-no-comment-strip", "q6", "in.csv").ErrorMessage);
        Assert.AreEqual("mlr: cannot parse q2: Unterminated double-quoted string", Parse(seams, "-s", "q2").ErrorMessage);
        Assert.AreEqual("mlr: cannot parse q3: Unterminated backslash-escape", Parse(seams, "-s", "q3").ErrorMessage);
    }
}
