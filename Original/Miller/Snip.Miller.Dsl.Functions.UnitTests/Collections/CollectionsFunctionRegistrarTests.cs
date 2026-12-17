namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

[TestClass]
public sealed class CollectionsFunctionRegistrarTests
{
    [TestMethod]
    public void Register_Registry_ImplementsEveryCollectionsFunction()
    {
        MillerFunctionRegistry registry = new();

        CollectionsFunctionRegistrar.Register(registry);

        string[] expected = [.. MillerFunctionNameTable.All.Where(row => row.Class == MillerFunctionClass.Collections).Select(row => row.Name).Order(StringComparer.Ordinal)];
        Assert.AreSequenceEqual(expected, registry.ImplementedNames.Order(StringComparer.Ordinal).ToArray());
    }

    [TestMethod]
    [DataRow("flatten", 2)]
    [DataRow("flatten", 3)]
    [DataRow("json_stringify", 1)]
    [DataRow("json_stringify", 2)]
    [DataRow("mapexcept", 1)]
    [DataRow("concat", 0)]
    public void Resolve_MillersArity_Resolves(string name, int argumentCount)
    {
        MillerFunctionResolution resolution = MillerFunctionRegistrars.CreateRegistry().Resolve(name, argumentCount);

        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, resolution.Outcome);
    }

    [TestMethod]
    public void Register_NullRegistry_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CollectionsFunctionRegistrar.Register(null!));
    }
}
