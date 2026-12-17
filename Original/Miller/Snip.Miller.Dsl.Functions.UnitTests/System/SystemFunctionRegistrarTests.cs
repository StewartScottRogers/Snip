namespace Snip.Miller.Dsl.Functions.SystemFunctions;

[TestClass]
public sealed class SystemFunctionRegistrarTests
{
    [TestMethod]
    public void Register_EmptyRegistry_ImplementsEverySystemFunction()
    {
        MillerFunctionRegistry registry = new();

        SystemFunctionRegistrar.Register(registry);

        CollectionAssert.AreEquivalent(
            new[] { "exec", "hostname", "next", "os", "stat", "system", "version" },
            registry.ImplementedNames.ToArray());
    }

    [TestMethod]
    public void Register_NullRegistry_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => SystemFunctionRegistrar.Register(null!));

    [TestMethod]
    [DataRow("hostname", 1, "mlr: function hostname invoked with 1 argument; expected 0")]
    [DataRow("system", 0, "mlr: function system invoked with 0 arguments; expected 1")]
    [DataRow("stat", 2, "mlr: function stat invoked with 2 arguments; expected 1")]
    public void Resolve_WrongArgumentCount_GivesMillersCountError(string name, int count, string expected) =>
        Assert.AreEqual(expected, MillerFunctionRegistrars.CreateRegistry().Resolve(name, count).Message);

    [TestMethod]
    [DataRow(0)]
    [DataRow(4)]
    public void Resolve_ExecWithAnyArgumentCount_Resolves(int count) =>
        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, MillerFunctionRegistrars.CreateRegistry().Resolve("exec", count).Outcome);
}
