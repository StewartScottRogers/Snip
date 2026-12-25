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

    /// <summary>As mlr has it with <c>-O</c>.</summary>
    [TestMethod]
    public void CleanWhitespace_OctalInference_GivesAnInt()
    {
        MillerFunctionContext context = MillerFunctionContextTests.CreateContext();
        context.InferType = text => MillerValue.InferFromText(text, leadingZeroIsOctal: true);
        MillerFunction function = MillerFunctionRegistrars.CreateRegistry().Resolve("clean_whitespace", 1).Implementation!;

        MillerValue result = function(new MillerFunctionCall("clean_whitespace", [MillerValue.FromString(" 010 ")], context));

        Assert.AreEqual(8L, result.IntValue);
    }

    /// <summary>A field of a record is never a boolean, but such a text is.</summary>
    [TestMethod]
    [DataRow("splita", "true;false", ";")]
    [DataRow("splitnv", "true;false", ";")]
    [DataRow("splitkv", "1=true;2=false", "=", ";")]
    [DataRow("unformat", "{}:{}", "true:false")]
    public void Call_BooleanWords_GiveBooleans(string name, params string[] arguments)
    {
        MillerFunction function = MillerFunctionRegistrars.CreateRegistry().Resolve(name, arguments.Length).Implementation!;

        MillerValue result = function(new MillerFunctionCall(name, [.. arguments.Select(MillerValue.FromString)], MillerFunctionContextTests.CreateContext()));

        MillerValue[] values = result.Kind == MillerValueKind.Array ? [.. result.ArrayValue] : [result.MapValue.Get("1"), result.MapValue.Get("2")];
        CollectionAssert.AreEqual(new[] { MillerValue.True, MillerValue.False }, values);
    }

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
