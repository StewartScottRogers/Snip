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
    public void CreateRegistry_ImplementsAll266FunctionsOfMiller6_24_0()
    {
        MillerFunctionRegistry registry = MillerFunctionRegistrars.CreateRegistry();

        string[] missing = [.. MillerFunctionNameTable.All.Select(row => row.Name).Where(name => !registry.ImplementedNames.Contains(name))];

        Assert.HasCount(266, MillerFunctionNameTable.All);
        Assert.HasCount(266, registry.ImplementedNames);
        Assert.IsEmpty(missing, string.Join(", ", missing));
    }

    [TestMethod]
    public void Resolve_EveryImplementedFunctionAtItsSmallestArgumentCount_IsResolved()
    {
        MillerFunctionRegistry registry = MillerFunctionRegistrars.CreateRegistry();

        foreach (MillerFunctionDescriptor descriptor in MillerFunctionNameTable.All.Where(row => registry.ImplementedNames.Contains(row.Name)))
        {
            int count = Enumerable.Range(0, 8).First(candidate => descriptor.Arity.DescribeArgumentCountError(descriptor.Name, candidate) is null);

            MillerFunctionResolution resolution = registry.Resolve(descriptor.Name, count);

            Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, resolution.Outcome, descriptor.Name);
            Assert.IsNotNull(resolution.Implementation, descriptor.Name);
        }
    }

    [TestMethod]
    public void Resolve_UnknownName_GivesMillersNameNotFound()
    {
        MillerFunctionResolution resolution = MillerFunctionRegistrars.CreateRegistry().Resolve("nosuch", 1);

        Assert.AreEqual(MillerFunctionResolutionOutcome.UnknownName, resolution.Outcome);
        Assert.AreEqual("mlr: function name not found: nosuch", resolution.Message);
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
