using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary>The string builtins whose one call may take long, called in a run that is cancelled already (ADR-0439).</summary>
[TestClass]
public sealed class JqStringCancellationTests
{
    [TestMethod]
    [DataRow("json")]
    [DataRow("text")]
    [DataRow("html")]
    [DataRow("uri")]
    [DataRow("urid")]
    [DataRow("base64")]
    [DataRow("base64d")]
    public void Format_ValueWhenCancelled_Stops(string format) => AssertStops("format", new JqArray([new JqNumber(1)]), new JqString(format));

    [TestMethod]
    [DataRow("csv")]
    [DataRow("tsv")]
    [DataRow("sh")]
    [DataRow("html")]
    [DataRow("uri")]
    [DataRow("urid")]
    public void Format_TextWhenCancelled_Stops(string format) =>
        AssertStops("format", format is "csv" or "tsv" or "sh" ? new JqArray([new JqString("a")]) : new JqString("a"), new JqString(format));

    [TestMethod]
    public void Split_WhenCancelled_Stops() => AssertStops("split", new JqString("a,b"), new JqString(","));

    [TestMethod]
    public void Match_WhenCancelled_Stops() => AssertStops("_match_impl", new JqString("a"), new JqString("a"), JqValue.Null, JqValue.False);

    private static void AssertStops(string name, JqValue input, params JqValue[] arguments)
    {
        JqBuiltinCatalogue catalogue = new();
        JqStringBuiltins.Register(catalogue);
        Assert.IsTrue(catalogue.TryFind(name, arguments.Length, out IJqBuiltin? builtin));

        Assert.ThrowsExactly<OperationCanceledException>(() => builtin!.Invoke(input, arguments, new CancellationToken(canceled: true)));
    }
}
