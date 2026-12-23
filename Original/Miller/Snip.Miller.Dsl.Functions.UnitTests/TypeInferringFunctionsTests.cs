namespace Snip.Miller.Dsl.Functions;

/// <summary>The functions that make typed values from text make them as the context says, measured from mlr 6.24.0 with <c>-S</c>.</summary>
[TestClass]
public sealed class TypeInferringFunctionsTests
{
    [TestMethod]
    [DataRow("splita", "3;4", ";")]
    [DataRow("splitnv", "3;4", ";")]
    [DataRow("splitkv", "1=3;2=4", "=", ";")]
    [DataRow("unformat", "{}:{}", "3:4")]
    [DataRow("json_parse", "[3,4]")]
    public void Call_StringInference_GivesStrings(string name, params string[] arguments)
    {
        MillerValue result = CallWithoutInference(name, arguments);

        IEnumerable<MillerValue> values = result.Kind == MillerValueKind.Array ? result.ArrayValue : [result.MapValue.Get("1"), result.MapValue.Get("2")];
        Assert.AreEqual("string 3,string 4", string.Join(',', values.Select(value => $"{value.TypeName} {value.OutputText}")));
    }

    [TestMethod]
    public void CleanWhitespace_StringInference_GivesAString() =>
        Assert.AreEqual(MillerValueKind.String, CallWithoutInference("clean_whitespace", " 3 ").Kind);

    [TestMethod]
    public void InferType_SetNull_Throws()
    {
        MillerFunctionContext context = MillerFunctionContextTests.CreateContext();

        Assert.ThrowsExactly<ArgumentNullException>(() => context.InferType = null!);
    }

    private static MillerValue CallWithoutInference(string name, params string[] arguments)
    {
        MillerFunctionContext context = MillerFunctionContextTests.CreateContext();
        context.InferType = MillerValue.FromString;
        MillerFunction function = MillerFunctionRegistrars.CreateRegistry().Resolve(name, arguments.Length).Implementation!;
        return function(new MillerFunctionCall(name, [.. arguments.Select(MillerValue.FromString)], context));
    }
}
