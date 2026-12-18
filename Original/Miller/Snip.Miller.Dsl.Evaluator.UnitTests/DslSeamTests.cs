using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// What no whole program reaches: the exception's default text, assignables the compiler never
/// nests, and the answers snip gives for the parts of the DSL it has not ported yet (ADR-0150).
/// </summary>
[TestClass]
public sealed class DslSeamTests
{
    [TestMethod]
    public void TheDefaultExceptionSaysTheProgramFailed()
    {
        MillerDslException exception = new();

        Assert.AreEqual("mlr: the DSL program failed.\n", exception.StandardErrorText);
        Assert.AreEqual(1, exception.ExitCode);
        Assert.IsFalse(exception.WritesEarlierOutput);
    }

    [TestMethod]
    public void AnIndexedTargetIsNeverIndexedAgain()
    {
        DslState state = new(new DslTestEnvironment().Environment);
        DslIndexedAssignable target = new(new DslLocalAssignable("x", null), [_ => MillerValue.FromString("k")]);

        target.AssignIndexed(state, MillerValue.FromInt(2), [MillerValue.FromString("j")]);
        target.UnassignIndexed(state, [MillerValue.FromString("j")]);

        Assert.IsNull(state.Locals.Get("x"));
    }

    [TestMethod]
    public void AnEnvironmentVariableIsNeverUnsetByIndex()
    {
        DslTestEnvironment fakes = new();
        fakes.Variables["X"] = "1";
        DslState state = new(fakes.Environment);
        DslEnvironmentAssignable target = new(_ => MillerValue.FromString("X"));

        target.UnassignIndexed(state, [MillerValue.FromInt(1)]);

        Assert.AreEqual("1", fakes.Variables["X"]);
    }

    [TestMethod]
    public void PositionalNamesAndNFWithNoRecordAreAbsentWhereMlrPanics()
    {
        // mlr 6.24.0 panics with a Go stack trace here (ADR-0150); snip gives absent.
        (string output, string error, int exitCode) = DslRun.Run(
            ["put", "func f() { return typeof($[[1]]) . typeof($[[[1]]]) . typeof(NF) } end { print f() }"],
            input: null);

        Assert.AreEqual("absentabsentabsent\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("end { dump }", "mlr: the DSL's DumpStatement is not yet ported to snip.\n")]
    [DataRow("end { emit > stderr, @x }", "mlr: the DSL's EmitStatement with a redirect is not yet ported to snip.\n")]
    [DataRow("end { emitp > \"x.txt\", @x, \"k\" }", "mlr: the DSL's EmitPStatement with a redirect is not yet ported to snip.\n")]
    [DataRow("end { emitf > stdout, @x }", "mlr: the DSL's EmitFStatement with a redirect is not yet ported to snip.\n")]
    [DataRow("end { print > stderr, 1 }", "mlr: the DSL's PrintStatement with a redirect is not yet ported to snip.\n")]
    [DataRow("end { f = func(a) { return a } }", "mlr: the DSL's UnnamedFunctionDefinition is not yet ported to snip.\n")]
    public void APartNotYetPortedFailsWhenTheVerbIsBuilt(string program, string expectedError)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", program], input: null);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(1, exitCode);
    }
}
