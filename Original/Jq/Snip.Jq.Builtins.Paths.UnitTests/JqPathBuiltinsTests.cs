using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// What <see cref="JqPathBuiltins.Register"/> adds to a catalogue, and what a program can call without it.
/// </summary>
[TestClass]
public sealed class JqPathBuiltinsTests
{
    [TestMethod]
    [DataRow("delpaths", 1)]
    [DataRow("setpath", 2)]
    public void Invoke_WhenCancelled_Stops(string name, int arity)
    {
        JqBuiltinCatalogue catalogue = new();
        JqPathBuiltins.Register(catalogue);
        JqArray value = new([new JqArray([new JqArray([JqValue.Null])]), new JqArray([new JqArray([JqValue.Null])])]);
        Assert.IsTrue(catalogue.TryFind(name, arity, out IJqBuiltin? builtin));

        Assert.ThrowsExactly<OperationCanceledException>(() => builtin!.Invoke(value, [.. Enumerable.Repeat(value, arity)], new CancellationToken(canceled: true)));
    }

    [TestMethod]
    public void Register_NullCatalogue_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqPathBuiltins.Register(null!));
    }

    [TestMethod]
    [DataRow("setpath", 2)]
    [DataRow("delpaths", 1)]
    public void Register_Catalogue_AddsTheCBuiltin(string name, int arity)
    {
        JqBuiltinCatalogue catalogue = new();

        JqPathBuiltins.Register(catalogue);

        Assert.IsTrue(catalogue.TryFind(name, arity, out IJqBuiltin? builtin));
        Assert.AreEqual(name, builtin.Name);
        Assert.AreEqual(arity, builtin.Arity);
    }

    [TestMethod]
    public void Compile_WithoutPathBuiltins_DelIsNotDefined()
    {
        JqCompilation compilation = new JqCompiler(new JqBuiltinCatalogue()).Compile("del(.a)", []);

        Assert.AreEqual(
            "jq: error: del/1 is not defined at <top-level>, line 1, column 1:\n    del(.a)\n    ^^^\njq: 1 compile error\n",
            compilation.RenderErrors("\n"));
    }
}
