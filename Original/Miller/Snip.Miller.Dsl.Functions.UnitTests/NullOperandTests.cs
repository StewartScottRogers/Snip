namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// What the arithmetic, bitwise, comparison and extremum functions give when an operand is JSON null, measured with
/// mlr 6.24.0: <c>mlr --ijson put -q 'print typeof($g + $i); print $g + $i'</c> on a record whose <c>g</c> is
/// <c>null</c>. Each row lists the answers beside 3, 2.5, true, empty, "abc", [1], {"y":1}, an error, absent and null.
/// </summary>
[TestClass]
public sealed class NullOperandTests
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    private static readonly MillerValue[] Operands =
    [
        MillerValue.FromInt(3), MillerValue.FromFloat(2.5), MillerValue.True, MillerValue.Empty, MillerValue.FromString("abc"),
        MillerValue.FromArray([MillerValue.FromInt(1)]), MapOf(("y", MillerValue.FromInt(1))), MillerValue.Error, MillerValue.Absent, MillerValue.Null,
    ];

    [TestMethod]
    [DataRow("+", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow("-", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow("*", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow("/", "int:0 | float:0 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("//", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("**", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow(".+", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow(".-", "int:-3 | float:-2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow(".*", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("./", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("%", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("&", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("|", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("^", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("<<", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow(">>", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow(">>>", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("<=>", "int:1 | int:1 | int:1 | int:1 | int:1 | absent: | absent: | int:1 | bool:true | int:0")]
    [DataRow("==", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:true")]
    [DataRow("!=", "bool:true | bool:true | bool:true | bool:true | bool:true | bool:true | bool:true | error:(error) | absent: | bool:false")]
    [DataRow("<", "bool:false | bool:false | bool:false | bool:false | bool:false | absent: | absent: | bool:false | bool:true | bool:false")]
    [DataRow("<=", "bool:false | bool:false | bool:false | bool:false | bool:false | absent: | absent: | bool:false | bool:true | bool:true")]
    [DataRow(">", "bool:true | bool:true | bool:true | bool:true | bool:true | absent: | absent: | bool:true | bool:false | bool:false")]
    [DataRow(">=", "bool:true | bool:true | bool:true | bool:true | bool:true | absent: | absent: | bool:true | bool:false | bool:true")]
    [DataRow("min", "int:3 | float:2.5 | bool:true | empty: | string:abc | int:1 | int:1 | error:(error) | null:null | null:null")]
    [DataRow("max", "null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null | absent: | null:null")]
    [DataRow("atan2", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("pow", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("roundm", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    public void Call_NullOnTheLeft_GivesMillersAnswers(string name, string expected) =>
        Assert.AreEqual(expected, string.Join(" | ", Operands.Select(operand => Evaluate(name, MillerValue.Null, operand))));

    [TestMethod]
    [DataRow("+", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow("-", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow("*", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow("/", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("//", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("**", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow(".+", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow(".-", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | null:null")]
    [DataRow(".*", "int:3 | float:2.5 | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("./", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("%", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("&", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("|", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("^", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | absent: | error:(error) | absent: | error:(error)")]
    [DataRow("<<", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow(">>", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow(">>>", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("<=>", "bool:true | bool:true | bool:true | bool:true | bool:true | absent: | absent: | bool:true | int:1 | int:0")]
    [DataRow("==", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:true")]
    [DataRow("!=", "bool:true | bool:true | bool:true | bool:true | bool:true | bool:true | bool:true | error:(error) | absent: | bool:false")]
    [DataRow("<", "bool:true | bool:true | bool:true | bool:true | bool:true | absent: | absent: | bool:true | bool:false | bool:false")]
    [DataRow("<=", "bool:true | bool:true | bool:true | bool:true | bool:true | absent: | absent: | bool:true | bool:false | bool:true")]
    [DataRow(">", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:true | bool:false")]
    [DataRow(">=", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:true | bool:true")]
    [DataRow("min", "int:3 | float:2.5 | bool:true | empty: | string:abc | int:1 | int:1 | error:(error) | null:null | null:null")]
    [DataRow("max", "null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null | absent: | null:null")]
    [DataRow("atan2", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("pow", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    [DataRow("roundm", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error)")]
    public void Call_NullOnTheRight_GivesMillersAnswers(string name, string expected) =>
        Assert.AreEqual(expected, string.Join(" | ", Operands.Select(operand => Evaluate(name, operand, MillerValue.Null))));

    [TestMethod]
    [DataRow("-", "null:null")]
    [DataRow("+", "null:null")]
    [DataRow("~", "absent:")]
    [DataRow("bitcount", "int:0")]
    [DataRow("abs", "null:null")]
    [DataRow("exp", "null:null")]
    public void Call_NullAlone_GivesMillersAnswer(string name, string expected) =>
        Assert.AreEqual(expected, Evaluate(name, MillerValue.Null));

    /// <summary>
    /// Measured: the modular, <c>logifit</c>, <c>urandint</c>, <c>urandrange</c>, <c>splita</c>, <c>splitax</c>, <c>=~</c> and
    /// <c>!=~</c> functions give back the first null, absent or error argument, and <c>strmatch</c> gives an error for null.
    /// </summary>
    [TestMethod]
    public void Call_FirstNullAbsentOrErrorArgument_IsTheAnswer()
    {
        MillerValue one = MillerValue.FromInt(1);
        MillerValue text = MillerValue.FromString("a");

        Assert.AreEqual("null:null", Evaluate("madd", text, one, MillerValue.Null));
        Assert.AreEqual("null:null", Evaluate("mmul", MillerValue.Null, MillerValue.Absent, one));
        Assert.AreEqual("absent:", Evaluate("mmul", MillerValue.Absent, MillerValue.Null, one));
        Assert.AreEqual("error:(error)", Evaluate("mmul", MillerValue.Error, MillerValue.Null, one));
        Assert.AreEqual("null:null", Evaluate("logifit", text, one, MillerValue.Null));
        Assert.AreEqual("null:null", Evaluate("logifit", MillerValue.Null, MillerValue.Error, one));
        Assert.AreEqual("null:null", Evaluate("urandint", text, MillerValue.Null));
        Assert.AreEqual("null:null", Evaluate("urandrange", MillerValue.Null, one));
        Assert.AreEqual("null:null", Evaluate("splita", MillerValue.Null, MillerValue.FromString(",")));
        Assert.AreEqual("null:null", Evaluate("splitax", MillerValue.Null, MillerValue.Error));
        Assert.AreEqual("error:(error)", Evaluate("splita", text, MillerValue.Null));
        Assert.AreEqual("null:null", Evaluate("=~", MillerValue.Null, text));
        Assert.AreEqual("null:null", Evaluate("=~", one, MillerValue.Null));
        Assert.AreEqual("null:null", Evaluate("!=~", MillerValue.Null, MillerValue.Absent));
        Assert.AreEqual("absent:", Evaluate("!=~", MillerValue.Absent, MillerValue.Null));
        Assert.AreEqual("error:(error)", Evaluate("strmatch", MillerValue.Null, text));
        Assert.AreEqual("error:(error)", Evaluate("strmatchx", MillerValue.Null, text));
    }

    /// <summary>Measured: <c>min({"p":null,"q":[1]})</c> and its kin, whose values fold without looking inside a collection.</summary>
    [TestMethod]
    public void MinAndMax_MapHoldingNullAndAnArray_GiveMillersAnswers()
    {
        MillerValue array = MillerValue.FromArray([MillerValue.FromInt(1)]);

        Assert.AreEqual("absent:", Evaluate("min", MapOf(("p", MillerValue.Null), ("q", array))));
        Assert.AreEqual("null:null", Evaluate("min", MapOf(("p", array), ("q", MillerValue.Null))));
        Assert.AreEqual("absent:", Evaluate("max", MapOf(("p", MillerValue.Null), ("q", array))));
        Assert.AreEqual("absent:", Evaluate("max", MapOf(("p", array), ("q", MillerValue.Null))));
    }

    /// <summary>Measured: <c>[null] == [null]</c> is true and <c>[null] != [null]</c> false.</summary>
    [TestMethod]
    public void EqualAndNotEqual_ArraysHoldingNull_CompareTheNullsEqual()
    {
        MillerValue left = MillerValue.FromArray([MillerValue.Null]);
        MillerValue right = MillerValue.FromArray([MillerValue.Null]);

        Assert.AreEqual("bool:true", Evaluate("==", left, right));
        Assert.AreEqual("bool:false", Evaluate("!=", left, right));
    }

    /// <summary>Measured: <c>sort_collection([5, null, "b", true])</c> puts null last.</summary>
    [TestMethod]
    public void SortCollection_ArrayHoldingNull_PutsNullLast()
    {
        MillerValue sorted = Call("sort_collection", MillerValue.FromArray([MillerValue.Null, MillerValue.FromInt(5), MillerValue.Null, MillerValue.FromString("b"), MillerValue.True]));

        Assert.AreEqual("5 true b null null", string.Join(' ', sorted.ArrayValue.Select(element => element.OutputText)));
    }

    /// <summary>Measured on <c>[null,1,2]</c>: null sorts last, so the median is 2 and the 99th percentile null.</summary>
    [TestMethod]
    public void MedianAndPercentile_ArrayHoldingNull_SortNullLast()
    {
        MillerValue array = MillerValue.FromArray([MillerValue.Null, MillerValue.FromInt(1), MillerValue.FromInt(2)]);

        Assert.AreEqual("int:2", Evaluate("median", array));
        Assert.AreEqual("int:2", Evaluate("percentile", array, MillerValue.FromInt(50)));
        Assert.AreEqual("null:null", Evaluate("percentile", array, MillerValue.FromInt(99)));
    }

    private static MillerValue MapOf(params (string Name, MillerValue Value)[] fields)
    {
        MillerMap map = new();
        foreach ((string name, MillerValue value) in fields)
        {
            map.Put(name, value);
        }

        return MillerValue.FromMap(map);
    }

    private static MillerValue Call(string name, params MillerValue[] arguments) =>
        Registry.Resolve(name, arguments.Length).Implementation!(new MillerFunctionCall(name, arguments, MillerFunctionContextTests.CreateContext()));

    private static string Evaluate(string name, params MillerValue[] arguments)
    {
        MillerValue result = Call(name, arguments);
        return $"{result.TypeName}:{result.OutputText}";
    }
}
