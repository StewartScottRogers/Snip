namespace Snip.Miller.Verbs.Contracts;

/// <summary>Flag values as mlr 6.24.0's <c>verb_utils.go</c> takes them; messages measured on <c>head -n</c>, <c>seqgen --start</c> and <c>step -a ewma -d</c>'s kin.</summary>
[TestClass]
public sealed class VerbArgumentCursorTests
{
    [TestMethod]
    [DataRow(new[] { "head", "-n" }, true, DisplayName = "a flag")]
    [DataRow(new[] { "head", "-" }, true, DisplayName = "a lone dash")]
    [DataRow(new[] { "head", "--" }, false, DisplayName = "the end of the flags")]
    [DataRow(new[] { "head", "then" }, false, DisplayName = "a word")]
    [DataRow(new[] { "head" }, false, DisplayName = "the end of the line")]
    public void AtFlag_NextArgument_IsAFlagWhenItStartsWithADash(string[] arguments, bool expected) =>
        Assert.AreEqual(expected, new VerbArgumentCursor("head", arguments, 0).AtFlag);

    [TestMethod]
    public void TakeText_Value_IsStoredAndPassed()
    {
        VerbArgumentCursor cursor = new("sub", ["cat", "then", "sub", "a", "b"], 2);
        string taken = string.Empty;

        VerbParseResult? stop = cursor.TakeText("-f", value => taken = value);

        Assert.IsNull(stop);
        Assert.AreEqual(("a", 4, "b"), (taken, cursor.Index, cursor.Current));
    }

    [TestMethod]
    public void TakeText_NoValue_GivesMillersMessage()
    {
        VerbParseResult? stop = new VerbArgumentCursor("seqgen", ["seqgen"], 0).TakeText("--start", _ => Assert.Fail());

        Assert.AreEqual((1, "mlr seqgen: option \"--start\" missing argument(s)\n"), (stop!.ExitCode, stop.StandardError));
    }

    [TestMethod]
    [DataRow("a,b", new[] { "a", "b" })]
    [DataRow("a,,b", new[] { "a", "", "b" })]
    [DataRow("", new string[0])]
    public void TakeNames_Value_IsSplitOnCommas(string value, string[] expected)
    {
        IReadOnlyList<string> names = ["not taken"];

        VerbParseResult? stop = new VerbArgumentCursor("cut", ["cut", value], 0).TakeNames("-f", taken => names = taken);

        Assert.IsNull(stop);
        Assert.AreSequenceEqual(expected, names);
    }

    [TestMethod]
    [DataRow("10", 10L)]
    [DataRow("+5", 5L)]
    [DataRow("-9223372036854775808", long.MinValue)]
    public void TakeInt_DecimalInt_IsStored(string value, long expected)
    {
        long number = 0;

        VerbParseResult? stop = new VerbArgumentCursor("head", ["head", value], 0).TakeInt(taken => number = taken);

        Assert.IsNull(stop);
        Assert.AreEqual(expected, number);
    }

    [TestMethod]
    [DataRow("x")]
    [DataRow("0x10")]
    [DataRow("1.5")]
    [DataRow(" 1")]
    [DataRow("9223372036854775808")]
    public void TakeInt_OtherText_NamesTheValueWhereTheFlagBelongs(string value)
    {
        VerbParseResult? stop = new VerbArgumentCursor("head", ["head", value], 0).TakeInt(_ => Assert.Fail());

        Assert.AreEqual((1, $"mlr head: could not scan flag \"{value}\" argument \"{value}\" as int\n"), (stop!.ExitCode, stop.StandardError));
    }

    [TestMethod]
    public void TakeInt_NoValue_IsGosPanic()
    {
        VerbParseResult? stop = new VerbArgumentCursor("head", ["head", "-n"], 1).TakeInt(_ => Assert.Fail());

        Assert.AreEqual((2, "panic: runtime error: index out of range [3] with length 3\n"), (stop!.ExitCode, stop.StandardError));
    }

    [TestMethod]
    [DataRow("1", 1.0)]
    [DataRow("-.5e1", -5.0)]
    [DataRow("2.", 2.0)]
    [DataRow("Inf", double.PositiveInfinity)]
    [DataRow("+infinity", double.PositiveInfinity)]
    [DataRow("-inf", double.NegativeInfinity)]
    [DataRow("NaN", double.NaN)]
    public void TakeFloat_GoFloat_IsStored(string value, double expected)
    {
        double number = 0;

        VerbParseResult? stop = new VerbArgumentCursor("histogram", ["histogram", value], 0).TakeFloat(taken => number = taken);

        Assert.IsNull(stop);
        Assert.AreEqual(expected, number);
    }

    [TestMethod]
    [DataRow("x")]
    [DataRow("-nan")]
    [DataRow("1e999")]
    [DataRow("1,000")]
    public void TakeFloat_OtherText_NamesTheValueWhereTheFlagBelongs(string value)
    {
        VerbParseResult? stop = new VerbArgumentCursor("histogram", ["histogram", value], 0).TakeFloat(_ => Assert.Fail());

        Assert.AreEqual((1, $"mlr histogram: could not scan flag \"{value}\" argument \"{value}\" as float\n"), (stop!.ExitCode, stop.StandardError));
    }
}
