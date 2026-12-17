using static Snip.Miller.Dsl.Functions.BooleanFunctions.BooleanTestValues;

namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0 (<c>error</c> stands for <c>!1</c>).</summary>
[TestClass]
public sealed class SelectionFunctionsTests
{
    [TestMethod]
    [DataRow("true", "1")]
    [DataRow("false", "2")]
    [DataRow("1", "(error)")]
    [DataRow("\"x\"", "(error)")]
    [DataRow("absent", "(error)")]
    [DataRow("\"\"", "(error)")]
    [DataRow("error", "(error)")]
    public void Choose_Condition_GivesMillersAnswer(string condition, string expected)
    {
        Assert.AreEqual(expected, Show(SelectionFunctions.Choose(Read(condition), Read("1"), Read("2"))));
    }

    [TestMethod]
    [DataRow("absent", "1", "1")]
    [DataRow("\"\"", "1", "")]
    [DataRow("2", "1", "2")]
    [DataRow("error", "7", "(error)")]
    public void AbsentCoalesce_Value_GivesMillersAnswer(string value, string fallback, string expected)
    {
        Assert.AreEqual(expected, Show(SelectionFunctions.AbsentCoalesce(Read(value), Read(fallback))));
    }

    [TestMethod]
    [DataRow("absent", "1", "1")]
    [DataRow("\"\"", "1", "1")]
    [DataRow("2", "1", "2")]
    [DataRow("error", "7", "(error)")]
    [DataRow("\"abc\"", "1", "abc")]
    public void AbsentOrEmptyCoalesce_Value_GivesMillersAnswer(string value, string fallback, string expected)
    {
        Assert.AreEqual(expected, Show(SelectionFunctions.AbsentOrEmptyCoalesce(Read(value), Read(fallback))));
    }

    [TestMethod]
    public void Operators_NullOperand_Throw()
    {
        MillerValue one = Read("1");
        Assert.ThrowsExactly<ArgumentNullException>(() => SelectionFunctions.Choose(null!, one, one));
        Assert.ThrowsExactly<ArgumentNullException>(() => SelectionFunctions.Choose(MillerValue.True, null!, one));
        Assert.ThrowsExactly<ArgumentNullException>(() => SelectionFunctions.Choose(MillerValue.True, one, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => SelectionFunctions.AbsentCoalesce(null!, one));
        Assert.ThrowsExactly<ArgumentNullException>(() => SelectionFunctions.AbsentCoalesce(one, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => SelectionFunctions.AbsentOrEmptyCoalesce(null!, one));
        Assert.ThrowsExactly<ArgumentNullException>(() => SelectionFunctions.AbsentOrEmptyCoalesce(one, null!));
    }
}
