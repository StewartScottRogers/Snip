namespace Snip.Miller.Dsl.Functions.HashingFunctions;

[TestClass]
public sealed class HashingFunctionRegistrarTests
{
    [TestMethod]
    public void Register_EmptyRegistry_ImplementsEveryHashingFunction()
    {
        MillerFunctionRegistry registry = new();

        HashingFunctionRegistrar.Register(registry);

        CollectionAssert.AreEquivalent(new[] { "md5", "sha1", "sha256", "sha512" }, registry.ImplementedNames.ToArray());
    }

    [TestMethod]
    public void Register_NullRegistry_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => HashingFunctionRegistrar.Register(null!));
}
