namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>Each operator called through the registry, with an answer measured on mlr 6.24.0.</summary>
[TestClass]
public sealed class BooleanFunctionRegistrarTests
{
    private static readonly MillerFunctionContext Context =
        new(TimeProvider.System, new FakeTimeZoneLookup(), new FakeSystemRunner(), new FakeFileStatusReader());

    [TestMethod]
    [DataRow("!", new[] { "true" }, "false")]
    [DataRow("&&", new[] { "true", "false" }, "false")]
    [DataRow("||", new[] { "true", "false" }, "true")]
    [DataRow("^^", new[] { "true", "true" }, "false")]
    [DataRow("==", new[] { "1", "1.0" }, "true")]
    [DataRow("!=", new[] { "1", "2" }, "true")]
    [DataRow("<", new[] { "1", "2" }, "true")]
    [DataRow("<=", new[] { "1", "1" }, "true")]
    [DataRow(">", new[] { "1", "2" }, "false")]
    [DataRow(">=", new[] { "1", "1" }, "true")]
    [DataRow("<=>", new[] { "1", "2" }, "-1")]
    [DataRow("=~", new[] { "\"abc\"", "\"b\"" }, "true")]
    [DataRow("!=~", new[] { "\"abc\"", "\"b\"" }, "false")]
    [DataRow("?:", new[] { "false", "1", "2" }, "2")]
    [DataRow("??", new[] { "absent", "1" }, "1")]
    [DataRow("???", new[] { "\"\"", "1" }, "1")]
    public void Register_EachOperator_IsCallableWithMillersArity(string name, string[] operands, string expected)
    {
        MillerFunctionRegistry registry = new();
        BooleanFunctionRegistrar.Register(registry);
        MillerFunctionResolution resolution = registry.Resolve(name, operands.Length);

        MillerValue result = resolution.Implementation!(new MillerFunctionCall(name, [.. operands.Select(BooleanTestValues.Read)], Context));

        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, resolution.Outcome);
        Assert.AreEqual(expected, BooleanTestValues.Show(result));
    }

    [TestMethod]
    public void Register_EveryBooleanClassName_IsImplemented()
    {
        MillerFunctionRegistry registry = new();

        BooleanFunctionRegistrar.Register(registry);

        Assert.HasCount(16, registry.ImplementedNames);
        Assert.AreEqual("mlr: function ?: invoked with 2 arguments; expected 3", registry.Resolve("?:", 2).Message);
    }
}
