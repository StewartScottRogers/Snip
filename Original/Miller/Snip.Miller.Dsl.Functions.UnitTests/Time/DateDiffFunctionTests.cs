namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0.</summary>
[TestClass]
public sealed class DateDiffFunctionTests
{
    [TestMethod]
    [DataRow("2020-01-01", "2023-05-15", "y", "3")]
    [DataRow("2020-01-01", "2023-05-15", "m", "40")]
    [DataRow("2020-01-01", "2023-05-15", "d", "1230")]
    [DataRow("2020-01-01", "2023-05-15", "ym", "4")]
    [DataRow("2020-01-01", "2023-05-15", "yd", "134")]
    [DataRow("2020-01-01", "2023-05-15", "md", "14")]
    [DataRow("2023-05-15", "2020-01-01", "y", "-3")]
    [DataRow("2023-05-15", "2020-01-01", "m", "-40")]
    [DataRow("2023-05-15", "2020-01-01", "d", "-1230")]
    [DataRow("2023-05-15", "2020-01-01", "ym", "-4")]
    [DataRow("2023-05-15", "2020-01-01", "yd", "-134")]
    [DataRow("2023-05-15", "2020-01-01", "md", "-14")]
    [DataRow("2020-01-01", "2023-05-15", "Y", "3")]
    [DataRow("2020-01-01", "2023-05-15", "MD", "14")]
    [DataRow("2020-01-31", "2020-02-29", "m", "0")]
    [DataRow("2020-01-31", "2020-03-01", "md", "-1")]
    [DataRow("2020-03-31", "2020-05-01", "md", "0")]
    [DataRow("2019-12-31", "2020-01-30", "md", "30")]
    [DataRow("2020-02-29", "2021-02-28", "y", "0")]
    [DataRow("2020-02-29", "2021-03-01", "yd", "0")]
    [DataRow("2019-03-01", "2020-02-29", "yd", "365")]
    [DataRow("2020-03-01", "2021-02-28", "yd", "364")]
    [DataRow("2020-06-15", "2021-03-10", "yd", "268")]
    [DataRow("2019-06-15", "2020-03-10", "yd", "269")]
    [DataRow("2020-05-20", "2020-06-10", "md", "21")]
    [DataRow("2020-06-10", "2020-05-20", "md", "-21")]
    [DataRow("2020-06-10", "2020-05-20", "m", "0")]
    [DataRow("2021-03-10", "2020-06-15", "yd", "-268")]
    [DataRow("2021-03-10", "2020-06-15", "ym", "-8")]
    public void DateDiff_Dates_GivesMillersDifference(string first, string second, string unit, string expected)
    {
        string firstSeconds = "f:" + TimeFunctionCalls.Invoke("strptime", "s:" + first, "s:%F");
        string secondSeconds = "f:" + TimeFunctionCalls.Invoke("strptime", "s:" + second, "s:%F");

        string actual = TimeFunctionCalls.Invoke("datediff", firstSeconds, secondSeconds, "s:" + unit);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:0", "i:86399", "s:d", "0")]
    [DataRow("i:0", "f:86400.5", "s:d", "1")]
    [DataRow("i:86399", "i:86400", "s:d", "1")]
    [DataRow("i:0", "i:1", "s:x", "(error)")]
    [DataRow("i:0", "i:1", "empty", "(error)")]
    [DataRow("i:0", "i:1", "i:1", "(error)")]
    [DataRow("i:0", "i:1", "absent", "(error)")]
    [DataRow("s:0", "i:1", "s:d", "(error)")]
    [DataRow("empty", "i:1", "s:d", "(error)")]
    [DataRow("absent", "i:1", "s:d", "(error)")]
    [DataRow("i:0", "absent", "s:d", "(error)")]
    [DataRow("i:0", "empty", "s:d", "(error)")]
    [DataRow("true", "i:1", "s:d", "(error)")]
    [DataRow("i:0", "s:abc", "s:d", "(error)")]
    public void DateDiff_Values_GivesMillersAnswer(string first, string second, string unit, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("datediff", first, second, unit);

        Assert.AreEqual(expected, actual);
    }
}
