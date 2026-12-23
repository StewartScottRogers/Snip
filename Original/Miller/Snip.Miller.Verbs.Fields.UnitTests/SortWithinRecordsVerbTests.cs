namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SortWithinRecordsVerbTests
{
    private const string Record = "1=a,2=,3=c,10=d,01=e,x2=f,x10=g,x02=h";

    [TestMethod]
    [DataRow(new string[0], "01=e,1=a,10=d,2=,3=c,x02=h,x10=g,x2=f\n")]
    [DataRow(new[] { "-r" }, "01=e,1=a,10=d,2=,3=c,x02=h,x10=g,x2=f\n")]
    [DataRow(new[] { "-n" }, "01=e,1=a,2=,3=c,10=d,x02=h,x2=f,x10=g\n")]
    [DataRow(new[] { "-n", "-r", "^x" }, "x02=h,x2=f,x10=g,1=a,2=,3=c,10=d,01=e\n")]
    [DataRow(new[] { "-r", "\"^X\"i" }, "x02=h,x10=g,x2=f,1=a,2=,3=c,10=d,01=e\n")]
    [DataRow(new[] { "-f", "x2,x10,1" }, "1=a,x10=g,x2=f,2=,3=c,10=d,01=e,x02=h\n")]
    [DataRow(new[] { "-r", "-f", "x2" }, "x2=f,1=a,2=,3=c,10=d,01=e,x10=g,x02=h\n", DisplayName = "-r makes -f's name a regex")]
    public void Run_Flags_SortsFields(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(SortWithinRecordsVerb.Entry).Run(Record, flags));

    [TestMethod]
    [DataRow("then")]
    [DataRow("+")]
    public void Parse_RegexFlagBeforeTheNextVerb_LeavesTheSeparator(string separator) =>
        Assert.AreEqual(2, new VerbTestRun(SortWithinRecordsVerb.Entry).Parse("-r", separator).NextArgumentIndex);

    [TestMethod]
    public void Run_Recursive_SortsMapsButNotThoseInArrays()
    {
        MillerValue unsorted = MillerValue.FromMap(TransformerRun.Map(("d", MillerValue.Empty), ("c", MillerValue.Empty)));
        MillerMap record = TransformerRun.Map(("b", MillerValue.FromMap(TransformerRun.Map(("y", unsorted), ("x", MillerValue.FromArray([unsorted]))))), ("a", MillerValue.Empty));

        MillerMap sorted = TransformerRun.On(SortWithinRecordsVerb.Entry, record, "-r");

        MillerMap inner = sorted.Get("b").MapValue;
        Assert.AreSequenceEqual(new[] { "a", "b" }, sorted.Names);
        Assert.AreSequenceEqual(new[] { "x", "y" }, inner.Names);
        Assert.AreSequenceEqual(new[] { "c", "d" }, inner.Get("y").MapValue.Names);
        Assert.AreSequenceEqual(new[] { "d", "c" }, inner.Get("x").ArrayValue[0].MapValue.Names);
        Assert.AreSequenceEqual(new[] { "y", "x" }, TransformerRun.On(SortWithinRecordsVerb.Entry, record).Get("b").MapValue.Names);
    }

    [TestMethod]
    public void Run_MapsNestedVeryDeep_DoesNotUseUpTheStack()
    {
        MillerMap record = new();
        for (int depth = 0; depth < 200_000; depth++)
        {
            record = TransformerRun.Map(("b", MillerValue.FromMap(record)), ("a", MillerValue.Empty));
        }

        MillerMap sorted = TransformerRun.On(SortWithinRecordsVerb.Entry, record, "-r");

        Assert.AreSequenceEqual(new[] { "a", "b" }, sorted.Get("b").MapValue.Names);
    }

    [TestMethod]
    [DataRow("(", "cannot compile regex [(]")]
    [DataRow("(?=a)", "cannot compile regex [(?=a)]")]
    public void Construct_BadRegex_StopsWithMillersMessage(string pattern, string expected) => AssertStops(expected, "-r", pattern);

    [TestMethod]
    public void Construct_SeveralNamesAsARegex_StopsWithMillersMessage() =>
        AssertStops("regex mode takes a single pattern; got 2 names: a,b. Use alternation in the regex (e.g. 'a|b') instead of a comma-list.", "-f", "a,b", "-r");

    [TestMethod]
    public void Parse_NoNamesAsARegex_IsGosPanic()
    {
        VerbParseResult result = new VerbTestRun(SortWithinRecordsVerb.Entry).Parse("-f", string.Empty, "-r");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual("panic: runtime error: index out of range [0] with length 0\n", result.StandardError);
    }

    [TestMethod]
    public void Parse_NamesMissing_IsRefused() =>
        Assert.AreEqual("mlr sort-within-records: option \"-f\" missing argument(s)\n", new VerbTestRun(SortWithinRecordsVerb.Entry).Parse("-f").StandardError);

    private static void AssertStops(string expected, params string[] flags)
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(SortWithinRecordsVerb.Entry).Run(Record, flags));

        Assert.AreEqual($"mlr sort-within-records: {expected}\n", exception.StandardErrorText);
    }
}
