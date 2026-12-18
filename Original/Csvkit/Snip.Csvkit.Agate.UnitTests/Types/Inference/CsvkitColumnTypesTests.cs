using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.Inference;

/// <summary>Pins csvkit 2.2.0's <c>CSVKitUtility.get_column_types</c> (<c>csvkit/cli.py</c>, lines 352-389).</summary>
[TestClass]
public sealed class CsvkitColumnTypesTests
{
    private static readonly PythonStructTimeTests.FixedTimeProvider Clock = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));

    /// <summary>
    /// Lines 373-387: <c>Boolean</c>, <c>TimeDelta</c>, <c>Date</c>, <c>DateTime</c>, <c>Text</c>, with
    /// <c>Number</c> at <c>insert(1)</c> by default, <c>insert(-2)</c> under <c>--date-format</c> and
    /// <c>insert(-1)</c> under <c>--datetime-format</c> (which line 382 checks first); an <c>--out-quoting</c>
    /// other than 2 changes nothing.
    /// </summary>
    [TestMethod]
    [DataRow(null, null, null, "Boolean Number TimeDelta Date DateTime Text")]
    [DataRow("%Y%m%d", null, null, "Boolean TimeDelta Date Number DateTime Text")]
    [DataRow(null, "%Y%m%d%H%M", null, "Boolean TimeDelta Date DateTime Number Text")]
    [DataRow("%Y%m%d", "%Y%m%d%H%M", 1, "Boolean TimeDelta Date DateTime Number Text")]
    [DataRow("", "", 3, "Boolean Number TimeDelta Date DateTime Text")]
    public void Get_Inference_OrdersTheTypes(string? dateFormat, string? datetimeFormat, int? outQuoting, string expected)
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(DateFormat: dateFormat, DatetimeFormat: datetimeFormat, OutQuoting: outQuoting), Clock);

        Assert.AreEqual(expected, Names(tester));
    }

    /// <summary>Lines 369-371: <c>--out-quoting 2</c> (<c>QUOTE_NONNUMERIC</c>) tests <c>Number</c> then <c>Text</c>.</summary>
    [TestMethod]
    public void Get_OutQuotingNonNumeric_TestsNumberThenText()
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(OutQuoting: 2), Clock);

        Assert.AreEqual("Number Text", Names(tester));
        Assert.IsInstanceOfType<AgateText>(tester.Run([["abc"]], ["a"])[0]);
    }

    /// <summary>Lines 362-363: <c>-I</c>/<c>--no-inference</c> tests only <c>Text</c>, so every column is text.</summary>
    [TestMethod]
    public void Get_NoInference_MakesEveryColumnText()
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(NoInference: true), Clock);

        IReadOnlyList<AgateDataType> types = tester.Run([["1", "2015-01-01", "yes"]], ["a", "b", "c"]);

        Assert.AreEqual("Text", Names(tester));
        Assert.IsTrue(types.All(type => type is AgateText));
    }

    /// <summary>
    /// Lines 353-358: the default null values <c>"", na, n/a, none, null, .</c> (case-insensitive) cast to None
    /// in every type, so a column of them and numbers is a <c>Number</c> column.
    /// </summary>
    [TestMethod]
    public void Get_DefaultNullValues_BecomeNone()
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(), Clock);
        string[] values = [string.Empty, "NA", "n/A", "None", "NULL", ".", "3"];

        AgateDataType type = tester.Run([.. values.Select(value => (IReadOnlyList<string?>)[value])], ["a"])[0];

        Assert.IsInstanceOfType<AgateNumber>(type);
        CollectionAssert.AreEqual(new object?[] { null, null, null, null, null, null }, values[..6].Select(type.Cast).ToArray());
        Assert.IsTrue(tester.PossibleTypes.All(possible => possible.NullValues.SequenceEqual(AgateNullValues.Default)));
    }

    /// <summary>Lines 353-354: <c>--blanks</c> leaves no null value, so a column of empty strings is <c>Text</c>.</summary>
    [TestMethod]
    public void Get_Blanks_LeavesNoNullValues()
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(Blanks: true), Clock);

        AgateDataType type = tester.Run([[string.Empty], [string.Empty]], ["a"])[0];

        Assert.IsInstanceOfType<AgateText>(type);
        Assert.AreEqual(string.Empty, type.Cast(string.Empty));
        Assert.IsTrue(tester.PossibleTypes.All(possible => possible.NullValues.Count == 0));
    }

    /// <summary>Lines 357-358: each <c>--null-value</c> is appended to the null values, also under <c>--blanks</c>.</summary>
    [TestMethod]
    [DataRow(false, typeof(AgateNumber))]
    [DataRow(true, typeof(AgateText))]
    public void Get_NullValue_IsAppended(bool blanks, Type expected)
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(Blanks: blanks, NullValues: ["-"]), Clock);

        AgateDataType type = tester.Run([["-"], ["2"], [string.Empty]], ["a"])[0];

        Assert.IsInstanceOfType(type, expected);
        Assert.IsNull(type.Cast("-"));
    }

    /// <summary>Without <c>--null-value</c>, <c>-</c> is not null and the column falls back to <c>Text</c>.</summary>
    [TestMethod]
    public void Get_NoNullValue_MixedColumnIsText()
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(), Clock);

        Assert.IsInstanceOfType<AgateText>(tester.Run([["-"], ["2"]], ["a"])[0]);
    }

    /// <summary>
    /// Lines 381-387 ("In order to parse dates like 20010101"): by default <c>Number</c> takes 20010101;
    /// under <c>--date-format %Y%m%d</c>, <c>Date</c> comes first and takes it.
    /// </summary>
    [TestMethod]
    public void Get_DateFormat_ReadsCompactDatesAsDates()
    {
        AgateTypeTester byDefault = CsvkitColumnTypes.Get(new CsvkitTypeArguments(), Clock);
        AgateTypeTester withFormat = CsvkitColumnTypes.Get(new CsvkitTypeArguments(DateFormat: "%Y%m%d"), Clock);

        AgateDataType number = byDefault.Run([["20010101"]], ["a"])[0];
        AgateDataType date = withFormat.Run([["20010101"]], ["a"])[0];

        Assert.IsInstanceOfType<AgateNumber>(number);
        Assert.AreEqual(new PythonDate(new DateOnly(2001, 1, 1)), date.Cast("20010101"));
    }

    /// <summary>Lines 378 and 382-383: <c>--datetime-format</c> reaches <c>DateTime</c>, which comes before <c>Number</c>.</summary>
    [TestMethod]
    public void Get_DatetimeFormat_ReadsCompactDateTimes()
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(DatetimeFormat: "%Y%m%d%H%M"), Clock);

        AgateDataType type = tester.Run([["201501011230"]], ["a"])[0];

        Assert.IsInstanceOfType<AgateDateTime>(type);
        Assert.AreEqual("2015-01-01 12:30:00", type.Cast("201501011230")!.ToString());
    }

    /// <summary>Lines 365-367: <c>--no-leading-zeroes</c> reaches <c>Number</c>, so 007 is not a number.</summary>
    [TestMethod]
    [DataRow(false, typeof(AgateNumber))]
    [DataRow(true, typeof(AgateText))]
    public void Get_NoLeadingZeroes_RefusesLeadingZeroNumbers(bool noLeadingZeroes, Type expected)
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(NoLeadingZeroes: noLeadingZeroes), Clock);

        Assert.IsInstanceOfType(tester.Run([["007"], ["12"]], ["a"])[0], expected);
    }

    /// <summary>Lines 365-367: <c>-L en_US</c> (the default) groups with <c>,</c> and reads <c>.</c> as the decimal point.</summary>
    [TestMethod]
    public void Get_EnUsLocale_ReadsGroupedNumbers()
    {
        AgateTypeTester tester = CsvkitColumnTypes.Get(new CsvkitTypeArguments(Locale: "en_US"), Clock);

        AgateDataType type = tester.Run([["1,234.5"], ["-2,000"]], ["a"])[0];

        Assert.IsInstanceOfType<AgateNumber>(type);
        Assert.AreEqual("1234.5", type.Cast("1,234.5")!.ToString());
    }

    /// <summary>Line 389 and the system clock: the tester is built without a clock too.</summary>
    [TestMethod]
    public void Get_SystemClock_BuildsTheTester()
    {
        Assert.HasCount(6, CsvkitColumnTypes.Get(new CsvkitTypeArguments()).PossibleTypes);
    }

    /// <summary><c>get_column_types</c> needs the arguments.</summary>
    [TestMethod]
    public void Get_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvkitColumnTypes.Get(null!));
    }

    private static string Names(AgateTypeTester tester) =>
        string.Join(' ', tester.PossibleTypes.Select(type => type.GetType().Name["Agate".Length..]));
}
