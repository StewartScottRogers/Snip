using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>The builtins whose one call may take long, called in a run that is cancelled already (ADR-0439).</summary>
[TestClass]
public sealed class JqBuiltinCancellationTests
{
    [TestMethod]
    [DataRow("sort", 0)]
    [DataRow("_sort_by_impl", 1)]
    [DataRow("_group_by_impl", 1)]
    [DataRow("unique", 0)]
    [DataRow("_unique_by_impl", 1)]
    [DataRow("min", 0)]
    [DataRow("_min_by_impl", 1)]
    [DataRow("max", 0)]
    [DataRow("_max_by_impl", 1)]
    [DataRow("bsearch", 1)]
    [DataRow("contains", 1)]
    [DataRow("tojson", 0)]
    [DataRow("tostring", 0)]
    [DataRow("_less", 2)]
    [DataRow("_equal", 2)]
    [DataRow("_minus", 2)]
    public void Invoke_ArrayWhenCancelled_Stops(string name, int arity)
    {
        JqArray array = new([new JqArray([new JqNumber(2)]), new JqArray([new JqNumber(1)])]);

        AssertStops(name, array, arity);
    }

    [TestMethod]
    [DataRow("explode", 0)]
    [DataRow("fromjson", 0)]
    [DataRow("_strindices", 1)]
    [DataRow("contains", 1)]
    [DataRow("_divide", 2)]
    public void Invoke_StringWhenCancelled_Stops(string name, int arity) => AssertStops(name, new JqString("[1]"), arity);

    [TestMethod]
    [DataRow("keys", 0)]
    [DataRow("_multiply", 2)]
    [DataRow("contains", 1)]
    public void Invoke_ObjectWhenCancelled_Stops(string name, int arity) =>
        AssertStops(name, new JqObject([new("b", JqValue.Null), new("a", JqValue.Null)]), arity);

    [TestMethod]
    public void Invoke_CodePointsWhenCancelled_Stops() => AssertStops("implode", new JqArray([new JqNumber(97)]), 0);

    /// <summary>A builtin that is soon done answers all the same: the evaluator looks before the next one.</summary>
    [TestMethod]
    public void Invoke_ShortBuiltinWhenCancelled_Answers() =>
        Assert.AreEqual(2.0, ((JqNumber)Find("length", 0).Invoke(new JqString("ab"), [], new CancellationToken(canceled: true))).Value);

    private static void AssertStops(string name, JqValue value, int arity)
    {
        IJqBuiltin builtin = Find(name, arity);
        JqValue[] arguments = [.. Enumerable.Repeat(value, arity)];

        Assert.ThrowsExactly<OperationCanceledException>(() => builtin.Invoke(value, arguments, new CancellationToken(canceled: true)));
        Assert.IsNotNull(builtin.Invoke(value, arguments));
    }

    private static IJqBuiltin Find(string name, int arity)
    {
        Assert.IsTrue(CoreProgramRunner.Catalogue(new FakeProcessHost()).TryFind(name, arity, out IJqBuiltin? builtin), name);
        return builtin!;
    }
}
