using Snip.Miller.Dsl.Parser;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Programs snip stops because they nest or recurse too deeply (ADR-0254): functions that call themselves without an
/// end, for which the pinned mlr 6.24.0 gave no answer in 550 seconds, and nesting far past what a person writes. They
/// run alone, since each garbage collection reads the whole of the deep stacks they fill.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class TooDeepProgramTests
{
    private const string TooDeep = "mlr: the DSL program nests or recurses too deeply.\n";

    [TestMethod]
    [DataRow("func f(n) {return f(n+1)} $y=f(1)", DisplayName = "a function")]
    [DataRow("subr s(n) {call s(n+1)} call s(1)", DisplayName = "a subroutine")]
    [DataRow("func f(a) {return apply(a, func(e) {return f([e])})} $y=f([1])", DisplayName = "through a higher-order function")]
    public void Put_RecursionWithoutEnd_GivesAnErrorAndExitCode1(string program)
    {
        (string output, string error, int exitCode) = SmallStackThread.Run(() => DslRun.Run(["put", program], "x=3\n"));

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(TooDeep, error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Put_NestedTooDeeply_GivesAnErrorAndExitCode1()
    {
        (string output, string error, int exitCode) = SmallStackThread.Run(() => DslRun.Run(["put", NestedTooDeeply], "x=3\n"));

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(TooDeep, error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void PutWithX_NestedTooDeeply_StillSaysSo()
    {
        (string output, string error, int exitCode) = SmallStackThread.Run(() => DslRun.Run(["put", "-X", NestedTooDeeply], "x=3\n"));

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(TooDeep, error);
        Assert.AreEqual(0, exitCode);
    }

    private static string NestedTooDeeply => "$y=" + new string('(', 1_000_000);
}
