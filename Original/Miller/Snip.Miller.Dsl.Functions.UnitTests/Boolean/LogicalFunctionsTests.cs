using static Snip.Miller.Dsl.Functions.BooleanFunctions.BooleanTestValues;

namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0 (<c>error</c> stands for <c>!1</c>).</summary>
[TestClass]
public sealed class LogicalFunctionsTests
{
    [TestMethod]
    [DataRow("true", "false")]
    [DataRow("false", "true")]
    [DataRow("1", "(error)")]
    [DataRow("\"abc\"", "(error)")]
    [DataRow("absent", "(error)")]
    [DataRow("\"\"", "(error)")]
    public void Not_Operand_GivesMillersAnswer(string operand, string expected)
    {
        Assert.AreEqual(expected, Show(LogicalFunctions.Not(Read(operand))));
    }

    [TestMethod]
    [DataRow("true", "false", "false")]
    [DataRow("true", "true", "true")]
    [DataRow("true", "absent", "absent")]
    [DataRow("absent", "true", "true")]
    [DataRow("absent", "false", "false")]
    [DataRow("absent", "absent", "absent")]
    [DataRow("1", "true", "(error)")]
    [DataRow("true", "1", "(error)")]
    [DataRow("\"\"", "true", "true")]
    [DataRow("true", "\"\"", "(error)")]
    [DataRow("false", "1", "false")]
    [DataRow("false", "absent", "false")]
    [DataRow("\"\"", "\"\"", "(error)")]
    [DataRow("\"\"", "absent", "absent")]
    [DataRow("\"\"", "1", "(error)")]
    [DataRow("absent", "1", "(error)")]
    [DataRow("absent", "\"\"", "absent")]
    [DataRow("error", "true", "(error)")]
    [DataRow("true", "error", "(error)")]
    [DataRow("absent", "error", "(error)")]
    [DataRow("\"\"", "error", "(error)")]
    [DataRow("false", "error", "false")]
    public void And_Operands_GiveMillersAnswer(string left, string right, string expected)
    {
        Assert.AreEqual(expected, Show(LogicalFunctions.And(Read(left), Read(right))));
    }

    [TestMethod]
    [DataRow("true", "false", "true")]
    [DataRow("false", "false", "false")]
    [DataRow("false", "true", "true")]
    [DataRow("true", "absent", "true")]
    [DataRow("absent", "false", "false")]
    [DataRow("absent", "absent", "absent")]
    [DataRow("1", "true", "(error)")]
    [DataRow("true", "1", "true")]
    [DataRow("true", "\"x\"", "true")]
    [DataRow("\"\"", "\"\"", "(error)")]
    [DataRow("\"\"", "absent", "absent")]
    [DataRow("\"\"", "false", "false")]
    [DataRow("absent", "1", "(error)")]
    [DataRow("false", "1", "(error)")]
    [DataRow("false", "absent", "absent")]
    [DataRow("error", "true", "(error)")]
    [DataRow("true", "error", "true")]
    [DataRow("false", "error", "(error)")]
    public void Or_Operands_GiveMillersAnswer(string left, string right, string expected)
    {
        Assert.AreEqual(expected, Show(LogicalFunctions.Or(Read(left), Read(right))));
    }

    [TestMethod]
    [DataRow("true", "false", "true")]
    [DataRow("true", "true", "false")]
    [DataRow("true", "absent", "(error)")]
    [DataRow("absent", "true", "(error)")]
    [DataRow("absent", "absent", "(error)")]
    [DataRow("1", "true", "(error)")]
    [DataRow("true", "1", "(error)")]
    public void Xor_Operands_GiveMillersAnswer(string left, string right, string expected)
    {
        Assert.AreEqual(expected, Show(LogicalFunctions.Xor(Read(left), Read(right))));
    }

    [TestMethod]
    public void Operators_NullOperand_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LogicalFunctions.Not(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => LogicalFunctions.And(null!, MillerValue.True));
        Assert.ThrowsExactly<ArgumentNullException>(() => LogicalFunctions.And(MillerValue.True, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => LogicalFunctions.Or(null!, MillerValue.True));
        Assert.ThrowsExactly<ArgumentNullException>(() => LogicalFunctions.Or(MillerValue.True, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => LogicalFunctions.Xor(null!, MillerValue.True));
        Assert.ThrowsExactly<ArgumentNullException>(() => LogicalFunctions.Xor(MillerValue.True, null!));
    }
}
