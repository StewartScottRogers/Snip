namespace Snip.Miller.Dsl.Functions.StringFunctions;

[TestClass]
public sealed class StringFunctionRegistrarTests
{
    [TestMethod]
    public void Register_EveryStringClassName_IsResolvedWithMillersArity()
    {
        MillerFunctionRegistry registry = new();

        StringFunctionRegistrar.Register(registry);

        foreach (MillerFunctionDescriptor descriptor in MillerFunctionNameTable.All.Where(row => row.Class == MillerFunctionClass.String))
        {
            Assert.Contains(descriptor.Name, registry.ImplementedNames);
        }

        Assert.AreEqual(MillerFunctionNameTable.All.Count(row => row.Class == MillerFunctionClass.String), registry.ImplementedNames.Count);
    }

    [TestMethod]
    public void Resolve_SubWithTwoArguments_GivesMillersCountError()
    {
        MillerFunctionResolution resolution = MillerFunctionRegistrars.CreateRegistry().Resolve("sub", 2);

        Assert.AreEqual("mlr: function sub invoked with 2 arguments; expected 3", resolution.Message);
    }

    [TestMethod]
    public void Register_NullRegistry_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => StringFunctionRegistrar.Register(null!));
}
