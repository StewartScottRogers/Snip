namespace Snip.Miller.Dsl.Functions;

[TestClass]
public sealed class MillerFunctionRegistrarsTests
{
    [TestMethod]
    public void All_OneRegistrarPerFunctionClass()
    {
        Assert.HasCount(Enum.GetValues<MillerFunctionClass>().Length, MillerFunctionRegistrars.All);
    }

    [TestMethod]
    public void CreateRegistry_RunsEveryRegistrar_EveryImplementedNameIsInTheTable()
    {
        MillerFunctionRegistry registry = MillerFunctionRegistrars.CreateRegistry();

        foreach (string name in registry.ImplementedNames)
        {
            Assert.IsTrue(MillerFunctionNameTable.TryFind(name, out _), name);
        }
    }

    [TestMethod]
    public void Registrars_NullRegistry_Throw()
    {
        foreach (Action<MillerFunctionRegistry> register in MillerFunctionRegistrars.All)
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => register(null!));
        }
    }
}
