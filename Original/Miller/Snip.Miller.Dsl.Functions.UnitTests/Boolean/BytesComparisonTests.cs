namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Bytes under the comparison, logical, absent-coalescing and regular-expression operators, on either side. Measured
/// on the pinned mlr 6.24.0, where <c>null</c> was <c>json_parse("null")</c>.
/// </summary>
[TestClass]
public sealed class BytesComparisonTests
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    private static readonly string[] Comparisons = ["==", "!=", "<", "<=", ">", ">=", "<=>"];

    /// <summary><paramref name="expected"/> holds the answers of <c>== != &lt; &lt;= &gt; &gt;=</c> and <c>&lt;=&gt;</c>, in that order.</summary>
    [TestMethod]
    [DataRow("1", "bytes:hi", "false true false false false false -1")]
    [DataRow("bytes:hi", "1", "false true false false false false 1")]
    [DataRow("1.5", "bytes:hi", "false true false false false false -1")]
    [DataRow("bytes:hi", "1.5", "false true false false false false 1")]
    [DataRow("true", "bytes:hi", "false true false false false false -1")]
    [DataRow("bytes:hi", "true", "false true false false false false 1")]
    [DataRow("empty", "bytes:hi", "false true false false false false -1")]
    [DataRow("bytes:hi", "empty", "false true false false false false 1")]
    [DataRow("abc", "bytes:hi", "false true false false false false -1")]
    [DataRow("bytes:hi", "abc", "false true false false false false 1")]
    [DataRow("6869", "bytes:hi", "false true false false false false -1")]
    [DataRow("bytes:hi", "6869", "false true false false false false 1")]
    [DataRow("array", "bytes:hi", "false true false false false false 1")]
    [DataRow("bytes:hi", "array", "false true false false false false -1")]
    [DataRow("map", "bytes:hi", "false true false false false false 1")]
    [DataRow("bytes:hi", "map", "false true false false false false -1")]
    [DataRow("error", "bytes:hi", "(error) (error) (error) (error) (error) (error) (error)")]
    [DataRow("bytes:hi", "error", "(error) (error) (error) (error) (error) (error) (error)")]
    [DataRow("absent", "bytes:hi", "(absent) (absent) (absent) (absent) (absent) (absent) (absent)")]
    [DataRow("bytes:hi", "absent", "(absent) (absent) (absent) (absent) (absent) (absent) (absent)")]
    [DataRow("null", "bytes:hi", "false true false false true true 1")]
    [DataRow("bytes:hi", "null", "false true false false false false -1")]
    [DataRow("bytes:hi", "bytes:hi", "true false false true false true 0")]
    [DataRow("bytes:ho", "bytes:hi", "false true false false true true 1")]
    [DataRow("bytes:hi", "bytes:ho", "false true true true false false -1")]
    [DataRow("bytes:h", "bytes:hi", "false true true true false false -1")]
    [DataRow("bytes:hi", "bytes:h", "false true false false true true 1")]
    [DataRow("bytes:", "bytes:hi", "false true true true false false -1")]
    [DataRow("bytes:hi", "bytes:", "false true false false true true 1")]
    [DataRow("bytes:ab", "bytes:hi", "false true true true false false -1")]
    [DataRow("bytes:hi", "bytes:ab", "false true false false true true 1")]
    public void Call_ComparisonWithBytes_GivesMeasuredAnswer(string left, string right, string expected)
    {
        string answers = string.Join(' ', Comparisons.Select(name => Describe(Call(name, left, right))));

        Assert.AreEqual(expected, answers);
    }

    [TestMethod]
    [DataRow("&&", "bytes:hi", "true", "error", "(error)")]
    [DataRow("&&", "true", "bytes:hi", "error", "(error)")]
    [DataRow("||", "bytes:hi", "false", "error", "(error)")]
    [DataRow("||", "false", "bytes:hi", "error", "(error)")]
    [DataRow("^^", "bytes:hi", "true", "error", "(error)")]
    [DataRow("??", "bytes:hi", "1", "bytes", "6869")]
    [DataRow("??", "absent", "bytes:hi", "bytes", "6869")]
    [DataRow("??", "empty", "bytes:hi", "empty", "")]
    [DataRow("??", "error", "bytes:hi", "error", "(error)")]
    [DataRow("???", "bytes:", "1", "bytes", "")]
    [DataRow("???", "absent", "bytes:hi", "bytes", "6869")]
    [DataRow("???", "empty", "bytes:hi", "bytes", "6869")]
    [DataRow("???", "error", "bytes:hi", "error", "(error)")]
    [DataRow("=~", "bytes:hi", "68", "bool", "true")]
    [DataRow("=~", "6869", "bytes:hi", "error", "(error)")]
    [DataRow("!=~", "bytes:hi", "68", "bool", "false")]
    [DataRow("!=~", "abc", "bytes:hi", "error", "(error)")]
    public void Call_OtherBinaryOperatorWithBytes_GivesMeasuredAnswer(string name, string left, string right, string expectedType, string expectedText)
    {
        MillerValue result = Call(name, left, right);

        Assert.AreEqual((expectedType, expectedText), (result.TypeName, result.OutputText));
    }

    [TestMethod]
    public void Call_NotOrTernaryConditionOnBytes_GivesError()
    {
        Assert.AreEqual("error", Call("!", "bytes:hi").TypeName);
        Assert.AreEqual("error", Call("?:", "bytes:hi", "1", "1").TypeName);
    }

    private static MillerValue Call(string name, params string[] operands)
    {
        MillerValue[] arguments = [.. operands.Select(Operand)];
        return Registry.Resolve(name, arguments.Length).Implementation!(new MillerFunctionCall(name, arguments, MillerFunctionContextTests.CreateContext()));
    }

    private static string Describe(MillerValue value) => value.Kind == MillerValueKind.Absent ? "(absent)" : value.OutputText;

    private static MillerValue Operand(string text) => text switch
    {
        "1" => MillerValue.FromInt(1),
        "1.5" => MillerValue.FromFloat(1.5),
        "true" => MillerValue.True,
        "false" => MillerValue.False,
        "empty" => MillerValue.Empty,
        "array" => MillerValue.FromArray([MillerValue.FromInt(1)]),
        "map" => MillerValue.FromMap(new MillerMap()),
        "error" => MillerValue.Error,
        "absent" => MillerValue.Absent,
        "null" => MillerValue.Null,
        _ when text.StartsWith("bytes:", StringComparison.Ordinal) => MillerValue.FromBytes(System.Text.Encoding.UTF8.GetBytes(text["bytes:".Length..])),
        _ => MillerValue.FromString(text),
    };
}
