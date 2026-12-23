using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>The text of values so deep that a walk that called itself for each level would end the process in a stack overflow.</summary>
[TestClass]
public sealed class DslValueTextTests
{
    [TestMethod]
    public void ForPrint_ArraysNested3000Deep_IndentsEveryLevel()
    {
        string[] lines = CreateText().ForPrint(NestedArrays(3_000, MillerValue.FromInt(7))).Split('\n');

        Assert.HasCount(5_999, lines);
        Assert.AreEqual(new string(' ', 5_998) + "[7]", lines[2_999]);
    }

    /// <summary>mlr 6.24.0 stops at the first absent it comes to.</summary>
    [TestMethod]
    public void Of_ArraysNested100000DeepHoldingAbsent_StopsAsMlr()
    {
        MillerDslException exception = Assert.ThrowsExactly<MillerDslException>(() => CreateText().Of(NestedArrays(100_000, MillerValue.Absent)));

        Assert.Contains("absent-values should not have been assigned", exception.StandardErrorText);
    }

    private static MillerValue NestedArrays(int levels, MillerValue innermost)
    {
        MillerValue value = innermost;
        for (int level = 0; level < levels; level++)
        {
            value = MillerValue.FromArray([value]);
        }

        return value;
    }

    private static DslValueText CreateText()
    {
        DslVerbEnvironment environment = new DslTestEnvironment().Environment;
        return new DslValueText(environment.Functions, environment.FunctionContext);
    }
}
