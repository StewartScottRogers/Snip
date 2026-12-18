using Snip.Jq.Evaluator.UnitTests.Engine;

namespace Snip.Jq.Evaluator.UnitTests.Paths;

/// <summary>
/// Path mode keeps recursive generators and calls in tail position off the thread's stack as value mode does
/// (ADR-0143): each runs a hundred thousand steps inside <c>path(...)</c> on a thread with .NET's default stack size,
/// with the output measured from jq-1.8.2 (<c>jq -nc PROGRAM</c>, BL-300). <c>range/3</c> yields numbers, which are
/// not paths, so its outputs are replaced with <c>null</c>, the value at the input's path.
/// </summary>
public sealed partial class JqPathEvaluatorTests
{
    [TestMethod]
    [DataRow("last(path(limit(100000; repeat(.a))))", "[\"a\"]")]
    [DataRow("[path(limit(100000; repeat(.a)))] | length", "100000")]
    [DataRow("last(path(range(0; 100000; 1) | null))", "[]")]
    [DataRow("reduce range(100000) as $_ (null; {a: .}) | path(until(.a == null; .a)) | length", "99999")]
    [DataRow("last(path(.a | limit(100000; while(true; .))))", "[\"a\"]")]
    [DataRow("last(path(.a | limit(100000; recurse(if . == null then . else empty end))))", "[\"a\"]")]
    [DataRow("def f: if .a == null then . else (.a | f) end; reduce range(100000) as $_ (null; {a: .}) | path(f) | length", "99999")]
    [DataRow("path(range(0; 3; 1))", ": Invalid path expression with result 0")]
    public void EvaluatePath_RecursiveGeneratorRunsAHundredThousandSteps_GivesJqsLastPathOnADefaultStack(string program, string expected)
    {
        string actual = DefaultStackRunner.Run(program);

        Assert.AreEqual(expected, actual);
    }
}
