using System.Numerics;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Common;

/// <summary>
/// Pins csvkit 2.2.0's <c>_init_common_parser</c> (<c>csvkit/cli.py</c> lines 159-267): each common option's
/// destination, type and default, and the <c>override_flags</c> that remove it. No csvkit binary exists to
/// measure (ADR-0066), so each expectation is read from that source.
/// </summary>
[TestClass]
public sealed class CommonOptionsTests
{
    [TestMethod]
    public void CreateParser_EveryCommonOptionGiven_StoresEachDestination()
    {
        string[] arguments =
        [
            "-d", ";", "-t", "-q", "'", "-u", "2", "-b", "-p", "\\", "-z", "10", "-e", "latin1", "-L", "de_DE", "-S",
            "--blanks", "--null-value", "x", "y", "--date-format", "%d", "--datetime-format", "%H", "--no-leading-zeroes",
            "-H", "-K", "2", "-v", "-l", "--add-bom", "--zero", "data.csv",
        ];

        ArgumentValues values = CommonTestParser.ParseOutcome(arguments).Values!;

        Assert.AreEqual(";", values["delimiter"]);
        Assert.IsTrue((bool)values["tabs"]!);
        Assert.AreEqual("'", values["quotechar"]);
        Assert.AreEqual(new BigInteger(2), values["quoting"]);
        Assert.IsFalse((bool)values["doublequote"]!);
        Assert.AreEqual("\\", values["escapechar"]);
        Assert.AreEqual(new BigInteger(10), values["field_size_limit"]);
        Assert.AreEqual("latin1", values["encoding"]);
        Assert.AreEqual("de_DE", values["locale"]);
        Assert.IsTrue((bool)values["skipinitialspace"]!);
        Assert.IsTrue((bool)values["blanks"]!);
        CollectionAssert.AreEqual(new object[] { "x", "y" }, ((IEnumerable<object?>)values["null_values"]!).ToArray());
        Assert.AreEqual("%d", values["date_format"]);
        Assert.AreEqual("%H", values["datetime_format"]);
        Assert.IsTrue((bool)values["no_leading_zeroes"]!);
        Assert.IsTrue((bool)values["no_header_row"]!);
        Assert.AreEqual(new BigInteger(2), values["skip_lines"]);
        Assert.IsTrue((bool)values["verbose"]!);
        Assert.IsTrue((bool)values["line_numbers"]!);
        Assert.IsTrue((bool)values["add_bom"]!);
        Assert.IsTrue((bool)values["zero_based"]!);
        Assert.AreEqual("data.csv", values["input_path"]);
    }

    [TestMethod]
    public void CreateParser_NoArguments_TakesCsvkitDefaults()
    {
        ArgumentValues values = CommonTestParser.ParseOutcome([]).Values!;

        Assert.IsNull(values["input_path"]);
        Assert.IsNull(values["delimiter"]);
        Assert.IsFalse((bool)values["tabs"]!);
        Assert.IsNull(values["quoting"]);
        Assert.IsTrue((bool)values["doublequote"]!);
        Assert.IsNull(values["field_size_limit"]);
        Assert.AreEqual("utf-8-sig", values["encoding"]);
        Assert.AreEqual("en_US", values["locale"]);
        Assert.IsEmpty((IEnumerable<object?>)values["null_values"]!);
        Assert.AreEqual(BigInteger.Zero, values["skip_lines"]);
        Assert.IsFalse((bool)values["line_numbers"]!);
        Assert.IsFalse((bool)values["add_bom"]!);
        Assert.IsFalse((bool)values["zero_based"]!);
    }

    [TestMethod]
    public void CreateParser_PythonIoEncodingSet_DefaultsEncodingToIt()
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvtool", string.Empty, string.Empty, [], name => name == "PYTHONIOENCODING" ? "latin1" : null);

        ArgumentValues values = parser.Parse([], CommonTestParser.Console).Values!;

        Assert.AreEqual("latin1", values["encoding"]);
    }

    [TestMethod]
    [DataRow("f", "input_path")]
    [DataRow("d", "delimiter")]
    [DataRow("t", "tabs")]
    [DataRow("q", "quotechar")]
    [DataRow("u", "quoting")]
    [DataRow("b", "doublequote")]
    [DataRow("p", "escapechar")]
    [DataRow("z", "field_size_limit")]
    [DataRow("e", "encoding")]
    [DataRow("L", "locale")]
    [DataRow("S", "skipinitialspace")]
    [DataRow("I", "blanks")]
    [DataRow("I", "null_values")]
    [DataRow("I", "date_format")]
    [DataRow("I", "datetime_format")]
    [DataRow("I", "no_leading_zeroes")]
    [DataRow("H", "no_header_row")]
    [DataRow("K", "skip_lines")]
    [DataRow("v", "verbose")]
    [DataRow("l", "line_numbers")]
    [DataRow("add-bom", "add_bom")]
    [DataRow("zero", "zero_based")]
    public void CreateParser_OverrideFlag_RemovesOnlyItsArguments(string flag, string destination)
    {
        ArgumentValues all = CommonTestParser.ParseOutcome([]).Values!;

        ArgumentValues values = CommonTestParser.ParseOutcome([], flag).Values!;

        Assert.IsTrue(all.Contains(destination));
        Assert.IsFalse(values.Contains(destination));
        Assert.IsTrue(values.Contains(destination == "encoding" ? "locale" : "encoding"));
    }

    [TestMethod]
    public void CreateParser_OverriddenOption_IsUnrecognised()
    {
        ArgumentParseOutcome outcome = CommonTestParser.ParseOutcome(["--zero"], "zero");

        Assert.AreEqual(2, outcome.ExitCode);
        StringAssert.EndsWith(outcome.StandardError, "csvtool: error: unrecognized arguments: --zero\n");
    }

    [TestMethod]
    public void CreateParser_QuotingOutsideCpython314Constants_IsAnInvalidChoice()
    {
        ArgumentParseOutcome outcome = CommonTestParser.ParseOutcome(["-u", "6"]);

        Assert.AreEqual(2, outcome.ExitCode);
        StringAssert.EndsWith(outcome.StandardError, "csvtool: error: argument -u/--quoting: invalid choice: '6' (choose from '0', '1', '2', '3', '4', '5')\n");
    }

    [TestMethod]
    public void CreateParser_Version_PrintsProgAndCsvkitVersion()
    {
        ArgumentParseOutcome outcome = CommonTestParser.ParseOutcome(["-V"], "f", "d", "t", "q", "u", "b", "p", "z", "e", "L", "S", "I", "H", "K", "v", "l", "add-bom", "zero");

        Assert.AreEqual(0, outcome.ExitCode);
        Assert.AreEqual("csvtool 2.2.0\n", outcome.StandardOutput);
    }

    [TestMethod]
    public void CreateParser_NullOverrideFlags_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CommonOptions.CreateParser("csvtool", string.Empty, string.Empty, null!, _ => null));
        Assert.ThrowsExactly<ArgumentNullException>(() => CommonOptions.CreateParser("csvtool", string.Empty, string.Empty, [], null!));
    }
}
