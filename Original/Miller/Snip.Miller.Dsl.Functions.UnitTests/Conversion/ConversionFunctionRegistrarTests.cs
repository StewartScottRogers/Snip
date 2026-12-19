namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

[TestClass]
public sealed class ConversionFunctionRegistrarTests
{
    private static readonly string[] ConversionNames =
        ["boolean", "bytes", "float", "fmtifnum", "fmtnum", "hexfmt", "int", "joink", "joinkv", "joinv", "splita", "splitax", "splitkv", "splitkvx", "splitnv", "splitnvx", "string"];

    [TestMethod]
    public void Register_EmptyRegistry_ImplementsEveryConversionFunction()
    {
        MillerFunctionRegistry registry = new();

        ConversionFunctionRegistrar.Register(registry);

        CollectionAssert.AreEquivalent(ConversionNames, registry.ImplementedNames.ToArray());
    }

    [TestMethod]
    [DataRow("boolean", 1)]
    [DataRow("bytes", 1)]
    [DataRow("float", 1)]
    [DataRow("fmtifnum", 2)]
    [DataRow("fmtnum", 2)]
    [DataRow("hexfmt", 1)]
    [DataRow("int", 1)]
    [DataRow("int", 2)]
    [DataRow("joink", 2)]
    [DataRow("joinkv", 3)]
    [DataRow("joinv", 2)]
    [DataRow("splita", 2)]
    [DataRow("splitax", 2)]
    [DataRow("splitkv", 3)]
    [DataRow("splitkvx", 3)]
    [DataRow("splitnv", 2)]
    [DataRow("splitnvx", 2)]
    [DataRow("string", 1)]
    public void CreateRegistry_ConversionNameAtMillersArity_Resolves(string name, int argumentCount)
    {
        MillerFunctionResolution resolution = MillerFunctionRegistrars.CreateRegistry().Resolve(name, argumentCount);

        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, resolution.Outcome);
        Assert.AreEqual(MillerFunctionClass.Conversion, resolution.Descriptor!.Class);
    }

    [TestMethod]
    public void Register_NullRegistry_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ConversionFunctionRegistrar.Register(null!));
    }
}
