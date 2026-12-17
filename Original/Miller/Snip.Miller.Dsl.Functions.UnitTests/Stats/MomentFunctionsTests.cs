using static Snip.Miller.Dsl.Functions.StatsFunctions.StatsCalls;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class MomentFunctionsTests
{
    [TestMethod]
    [DataRow("sum", new[] { "1", "2", "3" }, "6")]
    [DataRow("sum", new[] { "1", "2.5" }, "3.5")]
    [DataRow("sum", new string[0], "0")]
    [DataRow("sum", new[] { "1", "" }, "1")]
    [DataRow("sum", new[] { "9223372036854775807", "1" }, "9223372036854776000")]
    [DataRow("sum2", new[] { "1", "2", "3" }, "14")]
    [DataRow("sum2", new[] { "1.5" }, "2.25")]
    [DataRow("sum3", new[] { "1", "2", "3" }, "36")]
    [DataRow("sum4", new[] { "1", "2", "3" }, "98")]
    [DataRow("mean", new[] { "1", "2", "3", "4" }, "2.5")]
    [DataRow("mean", new[] { "1", "2", "3" }, "2")]
    [DataRow("mean", new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" }, "5.5")]
    [DataRow("mean", new[] { "", "" }, "0")]
    [DataRow("meaneb", new[] { "1", "2", "3", "4" }, "0.6454972243679028")]
    [DataRow("variance", new[] { "1", "2", "3", "4" }, "1.6666666666666667")]
    [DataRow("variance", new[] { "5", "5", "5" }, "0")]
    [DataRow("variance", new[] { "", "" }, "0")]
    [DataRow("stddev", new[] { "1", "2", "3", "4" }, "1.2909944487358056")]
    [DataRow("skewness", new[] { "1", "2", "3", "10" }, "0.6613622305514579")]
    [DataRow("skewness", new[] { "5", "5" }, "NaN")]
    [DataRow("kurtosis", new[] { "1", "2", "3", "10" }, "-0.7696000000000001")]
    [DataRow("kurtosis", new[] { "5", "5", "5" }, "NaN")]
    public void Moment_Numbers_GivesMillersAnswer(string name, string[] numbers, string expected) =>
        Assert.AreEqual(expected, Print(name, Numbers(numbers)));

    [TestMethod]
    public void Sum_Map_SumsTheValues() =>
        Assert.AreEqual("3", Print("sum", Map(("a", Number("1")), ("b", Number("2")))));

    [TestMethod]
    [DataRow("mean", new string[0])]
    [DataRow("meaneb", new[] { "1" })]
    [DataRow("variance", new[] { "1" })]
    [DataRow("variance", new string[0])]
    [DataRow("stddev", new[] { "1" })]
    [DataRow("skewness", new[] { "1" })]
    [DataRow("kurtosis", new[] { "1" })]
    public void Moment_TooFewElements_GivesEmpty(string name, string[] numbers) =>
        Assert.AreSame(MillerValue.Empty, Call(name, Numbers(numbers)));

    [TestMethod]
    [DataRow("sum")]
    [DataRow("sum2")]
    [DataRow("sum3")]
    [DataRow("sum4")]
    [DataRow("mean")]
    [DataRow("meaneb")]
    [DataRow("variance")]
    [DataRow("stddev")]
    [DataRow("skewness")]
    [DataRow("kurtosis")]
    public void Moment_NonNumericElement_GivesError(string name)
    {
        // Go panics for variance([1,"a"]) (an internal coding error); snip gives (error) (ADR-0108).
        Assert.AreSame(MillerValue.Error, Call(name, Array(Number("1"), Text("abc"))));
        Assert.AreSame(MillerValue.Error, Call(name, Map(("a", Number("1")), ("b", MillerValue.True))));
    }
}
