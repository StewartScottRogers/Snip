using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// Registration of the core builtins in a catalogue.
/// </summary>
[TestClass]
public sealed class JqCoreBuiltinsTests
{
    [TestMethod]
    [DataRow("length", 0)]
    [DataRow("_sort_by_impl", 1)]
    [DataRow("halt_error", 0)]
    [DataRow("halt_error", 1)]
    [DataRow("_greatereq", 2)]
    [DataRow("input_line_number", 0)]
    public void Register_Catalogue_AddsTheBuiltin(string name, int arity)
    {
        JqBuiltinCatalogue catalogue = CoreProgramRunner.Catalogue(new FakeProcessHost());

        bool found = catalogue.TryFind(name, arity, out IJqBuiltin? builtin);

        Assert.IsTrue(found);
        Assert.AreEqual(name, builtin!.Name);
    }

    [TestMethod]
    public void Register_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqCoreBuiltins.Register(null!, new FakeProcessHost()));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqCoreBuiltins.Register(new JqBuiltinCatalogue(), null!));
    }
}
