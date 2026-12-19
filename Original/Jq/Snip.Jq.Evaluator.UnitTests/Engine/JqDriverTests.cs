namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// The driver keeps jq's recursive generators and calls in tail position off the thread's stack (ADR-0143): each
/// program runs for a million steps on a thread with .NET's default stack size and gives the output measured from
/// jq-1.8.2 (<c>jq -nc PROGRAM</c>, BL-242 and BL-300). Before BL-300 the first six overflowed the stack at a few
/// thousand steps.
/// </summary>
[TestClass]
public sealed class JqDriverTests
{
    [TestMethod]
    [DataRow("[limit(1000000; repeat(1))] | length", "1000000")]
    [DataRow("last(range(0; 1000000; 1))", "999999")]
    [DataRow("0 | until(. >= 1000000; . + 1)", "1000000")]
    [DataRow("last(0 | while(. < 1000000; . + 1))", "999999")]
    [DataRow("last(0 | recurse(if . < 1000000 then . + 1 else empty end))", "1000000")]
    [DataRow("def f: if . >= 1000000 then . else (. + 1 | f) end; 0 | f", "1000000")]
    [DataRow("reduce range(1000000) as $x (0; . + $x)", "499999500000")]
    [DataRow("[range(1000000)] | length", "1000000")]
    public void TryNext_RecursiveGeneratorRunsAMillionSteps_GivesJqsOutputOnADefaultStack(string program, string expected)
    {
        string actual = DefaultStackRunner.Run(program);

        Assert.AreEqual(expected, actual);
    }
}
