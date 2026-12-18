namespace Snip.Miller.Verbs.Join;

/// <summary>join's flags and their errors; every message is measured from mlr 6.24.0 (<c>mlr join ...</c>, exit 1).</summary>
[TestClass]
public sealed class JoinFlagParserTests
{
    private static JoinParse Parse(params string[] arguments) => JoinFlagParser.Parse(["mlr", "join", .. arguments], 1, new FakeLeftFileFormat());

    private static JoinOptions Parsed(params string[] arguments)
    {
        JoinParse parse = Parse(arguments);
        Assert.AreEqual(JoinParseOutcome.Parsed, parse.Outcome, parse.ErrorMessage);
        return parse.Options!;
    }

    private static void AssertFails(string expectedMessage, params string[] arguments)
    {
        JoinParse parse = Parse(arguments);

        Assert.AreEqual(JoinParseOutcome.Failed, parse.Outcome);
        Assert.AreEqual(expectedMessage, parse.ErrorMessage);
        Assert.IsNull(parse.Options);
    }

    [TestMethod]
    public void Parse_OnlyRequiredFlags_GivesMlrDefaults()
    {
        JoinOptions options = Parsed("-f", "left.dkvp", "-j", "id");

        Assert.AreEqual("left.dkvp", options.LeftFileName);
        CollectionAssert.AreEqual(new[] { "id" }, options.OutputJoinFieldNames.ToArray());
        CollectionAssert.AreEqual(new[] { "id" }, options.LeftJoinFieldNames.ToArray());
        CollectionAssert.AreEqual(new[] { "id" }, options.RightJoinFieldNames.ToArray());
        Assert.IsNull(options.LeftKeepFieldNames);
        Assert.AreEqual(string.Empty, options.LeftPrefix);
        Assert.IsEmpty(options.RightPrefixes);
        Assert.IsTrue(options.EmitPairables);
        Assert.IsFalse(options.EmitLeftUnpairables);
        Assert.IsFalse(options.EmitRightUnpairables);
        Assert.IsFalse(options.IgnoreEmptyJoinFields);
        Assert.IsTrue(options.AllowUnsortedInput);
        Assert.IsNull(options.Prepipe);
        Assert.IsFalse(options.PrepipeIsRaw);
        Assert.IsEmpty(options.LeftFileFormatFlags);
    }

    [TestMethod]
    public void Parse_EveryValueFlag_SetsItsOption()
    {
        JoinOptions options = Parsed("-f", "l", "-j", "a,b", "-l", "c,d", "-r", "e,f", "--lk", "x,y", "--lp", "L_", "--rp-list", "A_,B_");

        CollectionAssert.AreEqual(new[] { "a", "b" }, options.OutputJoinFieldNames.ToArray());
        CollectionAssert.AreEqual(new[] { "c", "d" }, options.LeftJoinFieldNames.ToArray());
        CollectionAssert.AreEqual(new[] { "e", "f" }, options.RightJoinFieldNames.ToArray());
        CollectionAssert.AreEqual(new[] { "x", "y" }, options.LeftKeepFieldNames!.ToArray());
        Assert.AreEqual("L_", options.LeftPrefix);
        CollectionAssert.AreEqual(new[] { "A_", "B_" }, options.RightPrefixes.ToArray());
    }

    [TestMethod]
    public void Parse_LongLeftKeepAndSingleRightPrefix_SetTheirOptions()
    {
        JoinOptions options = Parsed("-f", "l", "-j", "a", "--left-keep-field-names", "x", "--rp-list", "A_,B_", "--rp", "R_");

        CollectionAssert.AreEqual(new[] { "x" }, options.LeftKeepFieldNames!.ToArray());
        CollectionAssert.AreEqual(new[] { "R_" }, options.RightPrefixes.ToArray());
    }

    /// <summary>Measured: <c>--rp-list ""</c> runs with no prefix, and <c>-j ""</c> pairs every right record with every left one.</summary>
    [TestMethod]
    public void Parse_EmptyLists_GiveOneEmptyPrefixAndNoJoinFields()
    {
        JoinOptions options = Parsed("-f", "l", "-j", "", "--rp-list", "", "--lk", "");

        Assert.IsEmpty(options.OutputJoinFieldNames);
        CollectionAssert.AreEqual(new[] { string.Empty }, options.RightPrefixes.ToArray());
        Assert.IsEmpty(options.LeftKeepFieldNames!);
    }

    [TestMethod]
    public void Parse_EverySwitch_SetsItsOption()
    {
        JoinOptions options = Parsed("-f", "l", "-j", "a", "--np", "--ul", "--ur", "--ignore-empty", "-s");

        Assert.IsFalse(options.EmitPairables);
        Assert.IsTrue(options.EmitLeftUnpairables);
        Assert.IsTrue(options.EmitRightUnpairables);
        Assert.IsTrue(options.IgnoreEmptyJoinFields);
        Assert.IsFalse(options.AllowUnsortedInput);
    }

    [TestMethod]
    public void Parse_SortedThenUnsorted_LastWins()
    {
        Assert.IsTrue(Parsed("-f", "l", "-j", "a", "--sorted-input", "-u").AllowUnsortedInput);
        Assert.IsFalse(Parsed("-f", "l", "-j", "a", "-u", "--sorted-input").AllowUnsortedInput);
    }

    /// <summary>Measured: mlr 6.24.0 accepts <c>--prepipe nosuchcmd</c> and reads the left file as it is.</summary>
    [TestMethod]
    public void Parse_Prepipes_AreKeptWithWhetherRaw()
    {
        JoinOptions quoted = Parsed("-f", "l", "-j", "a", "--prepipex", "x", "--prepipe", "gunzip");
        JoinOptions raw = Parsed("-f", "l", "-j", "a", "--prepipe", "x", "--prepipex", "zcat");

        Assert.AreEqual("gunzip", quoted.Prepipe);
        Assert.IsFalse(quoted.PrepipeIsRaw);
        Assert.AreEqual("zcat", raw.Prepipe);
        Assert.IsTrue(raw.PrepipeIsRaw);
    }

    [TestMethod]
    public void Parse_StopsAtFirstNonFlag_EndIsItsIndex()
    {
        JoinParse parse = Parse("-f", "l", "-j", "a", "then", "cat");

        Assert.AreEqual(6, parse.End);
    }

    /// <summary>Measured: <c>mlr join -f left.dkvp -j id -- right.dkvp</c> joins right.dkvp.</summary>
    [TestMethod]
    public void Parse_DoubleDash_StopsBeforeIt()
    {
        JoinParse parse = Parse("-f", "l", "-j", "a", "--", "-f", "x");

        Assert.AreEqual(JoinParseOutcome.Parsed, parse.Outcome);
        Assert.AreEqual(6, parse.End);
        Assert.AreEqual("l", parse.Options!.LeftFileName);
    }

    [TestMethod]
    public void Parse_AtEndOfLine_EndIsLineLength()
    {
        JoinParse parse = Parse("-f", "l", "-j", "a");

        Assert.AreEqual(6, parse.End);
    }

    [TestMethod]
    public void Parse_MainInputFlags_AreKeptForTheLeftFile()
    {
        FakeLeftFileFormat format = new();

        JoinParse parse = JoinFlagParser.Parse(["join", "--icsv", "-f", "l", "-i", "json", "-j", "a", "-n", "x"], 0, format);

        CollectionAssert.AreEqual(new[] { "--icsv", "-i", "json", "-n" }, parse.Options!.LeftFileFormatFlags.ToArray());
        Assert.AreEqual(9, parse.End);
        Assert.HasCount(1, format.CheckedFlags);
    }

    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public void Parse_Help_AsksForUsage(string flag)
    {
        JoinParse parse = Parse("-f", "l", flag, "--bogus");

        Assert.AreEqual(JoinParseOutcome.HelpRequested, parse.Outcome);
        Assert.IsNull(parse.ErrorMessage);
    }

    [TestMethod]
    public void Parse_NoLeftFile_FailsAsMlr()
    {
        AssertFails("mlr join: need left file name", "-j", "id");
    }

    /// <summary>Measured: <c>mlr join --prepipe -f</c> takes <c>-f</c> as the command.</summary>
    [TestMethod]
    public void Parse_PrepipeTakesTheNextFlag_NeedsLeftFile()
    {
        AssertFails("mlr join: need left file name", "--prepipe", "-f");
    }

    [TestMethod]
    public void Parse_NoOutputFieldNames_FailsAsMlr()
    {
        AssertFails("mlr join: need output field names", "-f", "left.dkvp", "-l", "id", "-r", "id");
    }

    [TestMethod]
    public void Parse_NothingToEmit_FailsAsMlr()
    {
        AssertFails("mlr join: all emit flags are unset; no output is possible", "-f", "left.dkvp", "--np");
    }

    [TestMethod]
    [DataRow("-l")]
    [DataRow("-r")]
    public void Parse_ListLengthsDiffer_FailsAsMlr(string flag)
    {
        AssertFails("mlr join: left, right, and output field lists must have same length", "-f", "left.dkvp", "-j", "id", flag, "a,b");
    }

    [TestMethod]
    [DataRow("-f")]
    [DataRow("-j")]
    [DataRow("--lp")]
    [DataRow("--rp-list")]
    [DataRow("--prepipe")]
    public void Parse_ValueFlagAtEnd_FailsAsMlr(string flag)
    {
        AssertFails($"mlr join: option \"{flag}\" missing argument(s)", "-f", "left.dkvp", flag);
    }

    [TestMethod]
    [DataRow("--bogus")]
    [DataRow("-")]
    public void Parse_UnknownFlag_FailsAsMlr(string flag)
    {
        AssertFails("mlr join: input format option not recognized", "-f", "left.dkvp", "-j", "id", flag, "right.dkvp");
    }

    [TestMethod]
    public void Parse_MainFlagMissingItsArgument_GivesTheMainTablesMessage()
    {
        AssertFails("mlr: option \"--ifs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.", "-f", "left.dkvp", "-j", "id", "--ifs");
    }

    /// <summary>Measured: <c>mlr join -f left.dkvp -j id -i bogus right.dkvp</c>; the format is checked before the other checks.</summary>
    [TestMethod]
    public void Parse_BadLeftFileFormat_FailsBeforeOtherChecks()
    {
        AssertFails("mlr join: unrecognized input format \"bogus\"", "-i", "bogus");
    }
}
