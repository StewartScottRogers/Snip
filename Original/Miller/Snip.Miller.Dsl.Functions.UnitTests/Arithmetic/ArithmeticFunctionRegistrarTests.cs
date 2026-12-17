namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

[TestClass]
public sealed class ArithmeticFunctionRegistrarTests
{
    private static readonly string[] ArithmeticNames =
        ["bitcount", "madd", "mexp", "mmul", "msub", "pow", "%", "&", "*", "**", "+", "-", ".*", ".+", ".-", "./", "/", "//", "<<", ">>", ">>>", "^", "|", "~"];

    [TestMethod]
    public void Register_EmptyRegistry_ImplementsEveryArithmeticFunction()
    {
        MillerFunctionRegistry registry = new();

        ArithmeticFunctionRegistrar.Register(registry);

        CollectionAssert.AreEquivalent(ArithmeticNames, registry.ImplementedNames.ToArray());
    }

    [TestMethod]
    [DataRow("bitcount", 1)]
    [DataRow("madd", 3)]
    [DataRow("mexp", 3)]
    [DataRow("mmul", 3)]
    [DataRow("msub", 3)]
    [DataRow("pow", 2)]
    [DataRow("**", 2)]
    [DataRow("+", 1)]
    [DataRow("+", 2)]
    [DataRow("-", 1)]
    [DataRow("-", 2)]
    [DataRow("~", 1)]
    [DataRow(">>>", 2)]
    public void CreateRegistry_ArithmeticNameAtMillersArity_Resolves(string name, int argumentCount)
    {
        MillerFunctionResolution resolution = MillerFunctionRegistrars.CreateRegistry().Resolve(name, argumentCount);

        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, resolution.Outcome);
        Assert.AreEqual(MillerFunctionClass.Arithmetic, resolution.Descriptor!.Class);
    }

    [TestMethod]
    public void Register_NullRegistry_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ArithmeticFunctionRegistrar.Register(null!));
    }
}
