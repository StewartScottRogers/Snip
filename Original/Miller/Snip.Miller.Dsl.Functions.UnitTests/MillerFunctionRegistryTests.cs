namespace Snip.Miller.Dsl.Functions;

[TestClass]
public sealed class MillerFunctionRegistryTests
{
    private static readonly MillerFunction Length = call => MillerValue.FromInt(call.Arguments[0].OutputText.Length);

    [TestMethod]
    public void Resolve_UnknownName_GivesMillersNameNotFound()
    {
        MillerFunctionResolution resolution = new MillerFunctionRegistry().Resolve("nosuch", 1);

        Assert.AreEqual(MillerFunctionResolutionOutcome.UnknownName, resolution.Outcome);
        Assert.AreEqual("mlr: function name not found: nosuch", resolution.Message);
        Assert.IsNull(resolution.Descriptor);
        Assert.IsNull(resolution.Implementation);
    }

    [TestMethod]
    [DataRow("strlen", 2, "mlr: function strlen invoked with 2 arguments; expected 1")]
    [DataRow("strlen", 0, "mlr: function strlen invoked with 0 arguments; expected 1")]
    [DataRow("systime", 1, "mlr: function systime invoked with 1 argument; expected 0")]
    [DataRow("sec2gmt", 3, "mlr: at CST BuildMultipleArityFunctionCallsiteNode: function name not found: sec2gmt")]
    [DataRow("sort", 0, "mlr: function sort takes minimum argument count 1; got 0")]
    [DataRow("sort", 3, "mlr: function sort takes maximum argument count 2; got 3")]
    [DataRow("mapselect", 0, "mlr: function mapselect takes minimum argument count 1; got 0")]
    public void Resolve_WrongArgumentCount_GivesMillersMeasuredMessage(string name, int count, string expected)
    {
        MillerFunctionRegistry registry = new();
        registry.Register("strlen", Length);

        MillerFunctionResolution resolution = registry.Resolve(name, count);

        Assert.AreEqual(MillerFunctionResolutionOutcome.WrongArgumentCount, resolution.Outcome);
        Assert.AreEqual(expected, resolution.Message);
        Assert.AreEqual(name, resolution.Descriptor!.Name);
        Assert.IsNull(resolution.Implementation);
    }

    [TestMethod]
    public void Resolve_MillerNameNotImplemented_GivesNotYetPorted()
    {
        MillerFunctionResolution resolution = new MillerFunctionRegistry().Resolve("strlen", 1);

        Assert.AreEqual(MillerFunctionResolutionOutcome.NotYetPorted, resolution.Outcome);
        Assert.AreEqual("snip data: function strlen not yet ported from Miller.", resolution.Message);
        Assert.AreEqual(MillerFunctionClass.String, resolution.Descriptor!.Class);
        Assert.IsNull(resolution.Implementation);
    }

    [TestMethod]
    public void Resolve_RegisteredFunction_GivesItsImplementation()
    {
        MillerFunctionRegistry registry = new();
        registry.Register("strlen", Length);

        MillerFunctionResolution resolution = registry.Resolve("strlen", 1);

        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, resolution.Outcome);
        Assert.AreSame(Length, resolution.Implementation);
        Assert.IsNull(resolution.Message);
        Assert.AreSequenceEqual(["strlen"], registry.ImplementedNames);
    }

    [TestMethod]
    public void Register_NameMillerLacks_Throws()
    {
        MillerFunctionRegistry registry = new();

        Assert.ThrowsExactly<ArgumentException>(() => registry.Register("nosuch", Length));
    }

    [TestMethod]
    public void Register_SameNameTwice_Throws()
    {
        MillerFunctionRegistry registry = new();
        registry.Register("strlen", Length);

        Assert.ThrowsExactly<ArgumentException>(() => registry.Register("strlen", Length));
    }

    [TestMethod]
    public void Register_NullImplementation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerFunctionRegistry().Register("strlen", null!));
    }
}
