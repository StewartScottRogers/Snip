namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// Conditions that are not boolean: mlr 6.24.0 ends the message with
/// <c> at DSL expression line L column C</c>, where the condition starts. Every message was
/// measured whole with the pinned binary
/// (<c>mode</c> <c>put</c> runs over <see cref="DslRun.Input"/>, <c>n</c> runs <c>mlr -n</c>).
/// </summary>
[TestClass]
public sealed class DslConditionErrorMeasuredTests
{
    [TestMethod]
    [DataRow("put", "for (i = 0; 3; i += 1) { }", "", "mlr: for-loop continuation did not evaluate to boolean at DSL expression line 1 column 13\n", 1)]
    [DataRow("put", "while ($nosuch) { }", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 8\n", 1)]
    [DataRow("put", "do { } while (1)", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 15\n", 1)]
    [DataRow("put", "if (1) { $y = 1 }", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 5\n", 1)]
    [DataRow("put", "if ($nosuch) { $y = 1 } elif (false) { $y = 2 } else { $y = 3 }", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 5\n", 1)]
    [DataRow("put", "NR { $y = 1 }", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 1\n", 1)]
    [DataRow("n", "subr s() { if (1) {} } end { call s(); print \"after\" }", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 16\n", 1)]
    [DataRow("n", "end { if (false) { print 1 } elif (1) { print 2 } }", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 36\n", 1)]
    [DataRow("n", "end { if (1) { print 1 } }", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 11\n", 1)]
    [DataRow("n", "end { while (1) { } }", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 14\n", 1)]
    [DataRow("n", "end { i = 0; do { i += 1 } while (i); }", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 35\n", 1)]
    [DataRow("n", "end { for (i = 0; i += 1, 3; i += 1) { print i } }", "", "mlr: for-loop continuation did not evaluate to boolean at DSL expression line 1 column 27\n", 1)]
    [DataRow("put", "if (1 + 2) {}", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 7\n", 1)]
    [DataRow("put", "if ([1]) {}", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 1\n", 1)]
    [DataRow("put", "\n\nif ([1]) {}", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 1\n", 1)]
    [DataRow("put", "if (true ? 1 : 3) {}", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 10\n", 1)]
    [DataRow("put", "func f(x) { return x } if (f(1)) {}", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 28\n", 1)]
    [DataRow("put", "1 + 1 {}", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 3\n", 1)]
    [DataRow("put", "for (;1;) {}", "", "mlr: for-loop continuation did not evaluate to boolean at DSL expression line 1 column 7\n", 1)]
    [DataRow("put", "\r\n\r\n if (1) {}", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 3 column 6\n", 1)]
    [DataRow("put", "# comment\n  if (1) {}", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 2 column 7\n", 1)]
    [DataRow("put", "$x=\"\u20ac\"; if (1) {}", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 15\n", 1)]
    [DataRow("put", "'if (1) {}'", "", "mlr: conditional expression did not evaluate to boolean at DSL expression line 1 column 5\n", 1)]
    public void MatchesMlrWithTheLocation(string mode, string program, string expectedOutput, string expectedError, int expectedExitCode)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", program], mode == "n" ? null : DslRun.Input);

        Assert.AreEqual(expectedOutput, output, program);
        Assert.AreEqual(expectedError, error, program);
        Assert.AreEqual(expectedExitCode, exitCode, program);
    }

    [TestMethod]
    public void EachExpressionCountsItsLinesFromOne()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-e", "$x=1", "-e", "\n if (1) {}"]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("mlr: conditional expression did not evaluate to boolean at DSL expression line 2 column 6\n", error);
        Assert.AreEqual(1, exitCode);
    }
}
