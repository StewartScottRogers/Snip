using Snip.Jq.Evaluator.Catalogue;

namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary>Registering the string builtins.</summary>
[TestClass]
public sealed class JqStringBuiltinsTests
{
    [TestMethod]
    [DataRow("startswith", 1)]
    [DataRow("endswith", 1)]
    [DataRow("split", 1)]
    [DataRow("trim", 0)]
    [DataRow("ltrim", 0)]
    [DataRow("rtrim", 0)]
    [DataRow("format", 1)]
    [DataRow("_match_impl", 3)]
    public void Register_Catalogue_AddsBuiltin(string name, int arity)
    {
        JqBuiltinCatalogue catalogue = new();

        JqStringBuiltins.Register(catalogue);

        Assert.IsTrue(catalogue.TryFind(name, arity, out IJqBuiltin? builtin));
        Assert.AreEqual(name, builtin.Name);
        Assert.AreEqual(arity, builtin.Arity);
    }

    [TestMethod]
    public void Register_NullCatalogue_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqStringBuiltins.Register(null!));
    }
}
