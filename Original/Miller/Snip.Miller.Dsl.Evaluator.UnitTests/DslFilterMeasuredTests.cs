namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// <c>mlr filter '...' in.dkvp</c> end to end: each row's output, error text and exit code were
/// measured with the pinned mlr 6.24.0 over <see cref="DslRun.Input"/>.
/// </summary>
[TestClass]
public sealed class DslFilterMeasuredTests
{
    [TestMethod]
    [DataRow("$a > 2", "a=3,b=,c=world\na=5,b=x7,c=abc\n", "", 0)]
    [DataRow("$a > 2; $nosuch", "", "", 0)]
    [DataRow("$nosuch", "", "", 0)]
    [DataRow("if (false) { true }", "", "mlr: filter expression did not evaluate to boolean: got null value null\n", 1)]
    [DataRow("3", "", "mlr: filter expression did not evaluate to boolean: got 3 value int\n", 1)]
    [DataRow("null", "", "mlr: filter expression did not evaluate to boolean: got null value null\n", 1)]
    [DataRow("$b", "", "mlr: filter expression did not evaluate to boolean: got 2 value int\n", 1)]
    [DataRow("$a == 1 || $c == \"abc\"", "a=1,b=2,c=hello\na=5,b=x7,c=abc\n", "", 0)]
    [DataRow("true; false", "", "", 0)]
    [DataRow("false; true", "a=1,b=2,c=hello\na=3,b=,c=world\na=5,b=x7,c=abc\n", "", 0)]
    [DataRow("func f() { return true } f()", "a=1,b=2,c=hello\na=3,b=,c=world\na=5,b=x7,c=abc\n", "", 0)]
    [DataRow("filter true", "", "mlr: filter expressions must not also contain the \"filter\" keyword\n", 1)]
    [DataRow("NR == 2 { $y = 1 } true", "a=1,b=2,c=hello\na=3,b=,c=world,y=1\na=5,b=x7,c=abc\n", "", 0)]
    [DataRow("$y = 1", "", "mlr: filter expression did not evaluate to boolean: got null value null\n", 1)]
    [DataRow("begin { @n = 0 } @n += 1; @n > 1", "a=3,b=,c=world\na=5,b=x7,c=abc\n", "", 0)]
    [DataRow("$c =~ \"^(w)\"", "a=3,b=,c=world\n", "", 0)]
    [DataRow("!($a > 2)", "a=1,b=2,c=hello\n", "", 0)]
    public void FilterMatchesMlr(string program, string expectedOutput, string expectedError, int expectedExitCode)
    {
        (string output, string error, int exitCode) = DslRun.Run(["filter", program]);

        Assert.AreEqual(expectedOutput, output, program);
        Assert.AreEqual(expectedError, error, program);
        Assert.AreEqual(expectedExitCode, exitCode, program);
    }
}
