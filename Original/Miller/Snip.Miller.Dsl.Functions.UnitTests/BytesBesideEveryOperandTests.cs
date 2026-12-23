namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// The type and text every operator, <c>min</c>, <c>max</c> and the collating sorts give for bytes, measured with
/// <c>mlr -n put 'end{print typeof(...); print ...}'</c> on the pinned mlr 6.24.0. Each row of the operator tests lists
/// the answers beside 1, 2.5, true, empty, "abc", [1], {"a":1}, an error, absent, null and <c>bytes("ho")</c>; an array
/// or a map is given by its type alone.
/// </summary>
[TestClass]
public sealed class BytesBesideEveryOperandTests
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    private static readonly MillerValue Hi = Bytes("hi");

    private static readonly MillerValue[] Operands =
    [
        MillerValue.FromInt(1), MillerValue.FromFloat(2.5), MillerValue.True, MillerValue.Empty, MillerValue.FromString("abc"),
        MillerValue.FromArray([MillerValue.FromInt(1)]), MapOf(("a", MillerValue.FromInt(1))), MillerValue.Error, MillerValue.Absent, MillerValue.Null, Bytes("ho"),
    ];

    [TestMethod]
    [DataRow("+", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("-", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("*", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("/", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("//", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("%", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("**", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error) | error:(error)")]
    [DataRow(".+", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(".-", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(".*", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("./", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("&", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("|", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("^", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("<<", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(">>", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(">>>", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(".", "error:(error) | error:(error) | error:(error) | bytes:6869 | error:(error) | error:(error) | error:(error) | error:(error) | bytes:6869 | bytes:6869 | bytes:6869686f")]
    [DataRow("==", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:false | bool:false")]
    [DataRow("!=", "bool:true | bool:true | bool:true | bool:true | bool:true | bool:true | bool:true | error:(error) | absent: | bool:true | bool:true")]
    [DataRow("<", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:false | bool:true")]
    [DataRow("<=", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:false | bool:true")]
    [DataRow(">", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:false | bool:false")]
    [DataRow(">=", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:false | bool:false")]
    [DataRow("<=>", "int:1 | int:1 | int:1 | int:1 | int:1 | int:-1 | int:-1 | error:(error) | absent: | int:-1 | int:-1")]
    [DataRow("&&", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error) | error:(error)")]
    [DataRow("||", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error) | error:(error)")]
    [DataRow("^^", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("??", "bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869")]
    [DataRow("???", "bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869 | bytes:6869")]
    [DataRow("=~", "error:(error) | error:(error) | error:(error) | bool:true | bool:false | error:(error) | error:(error) | error:(error) | absent: | null:null | error:(error)")]
    [DataRow("!=~", "error:(error) | error:(error) | error:(error) | bool:false | bool:true | error:(error) | error:(error) | error:(error) | absent: | null:null | error:(error)")]
    [DataRow("min", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("max", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | null:null | error:(error)")]
    public void Call_BytesOnTheLeft_GivesMillersAnswers(string name, string expected) =>
        Assert.AreEqual(expected, string.Join(" | ", Operands.Select(operand => Describe(Call(name, Hi, operand)))));

    [TestMethod]
    [DataRow("+", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("-", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("*", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("/", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("//", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("%", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("**", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error) | error:(error)")]
    [DataRow(".+", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(".-", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(".*", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("./", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("&", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("|", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("^", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("<<", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(">>", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(">>>", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(".", "error:(error) | error:(error) | error:(error) | bytes:6869 | error:(error) | error:(error) | absent: | error:(error) | bytes:6869 | bytes:6869 | bytes:686f6869")]
    [DataRow("==", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:false | bool:false")]
    [DataRow("!=", "bool:true | bool:true | bool:true | bool:true | bool:true | bool:true | bool:true | error:(error) | absent: | bool:true | bool:true")]
    [DataRow("<", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:false | bool:false")]
    [DataRow("<=", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:false | bool:false")]
    [DataRow(">", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:true | bool:true")]
    [DataRow(">=", "bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | bool:false | error:(error) | absent: | bool:true | bool:true")]
    [DataRow("<=>", "int:-1 | int:-1 | int:-1 | int:-1 | int:-1 | int:1 | int:1 | error:(error) | absent: | int:1 | int:1")]
    [DataRow("&&", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("||", "error:(error) | error:(error) | bool:true | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("^^", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("??", "int:1 | float:2.5 | bool:true | empty: | string:abc | array | map | error:(error) | bytes:6869 | null:null | bytes:686f")]
    [DataRow("???", "int:1 | float:2.5 | bool:true | bytes:6869 | string:abc | array | map | error:(error) | bytes:6869 | null:null | bytes:686f")]
    [DataRow("=~", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | null:null | error:(error)")]
    [DataRow("!=~", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | null:null | error:(error)")]
    [DataRow("min", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow("max", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | null:null | error:(error)")]
    public void Call_BytesOnTheRight_GivesMillersAnswers(string name, string expected) =>
        Assert.AreEqual(expected, string.Join(" | ", Operands.Select(operand => Describe(Call(name, operand, Hi)))));

    [TestMethod]
    [DataRow("+")]
    [DataRow("-")]
    [DataRow("~")]
    [DataRow("!")]
    [DataRow("bitcount")]
    [DataRow("min")]
    [DataRow("max")]
    public void Call_BytesAlone_GivesError(string name) => Assert.AreEqual("error:(error)", Describe(Call(name, Hi)));

    [TestMethod]
    public void Ternary_Bytes_IsAnErrorAsConditionAndKeptAsABranch()
    {
        MillerValue one = MillerValue.FromInt(1);

        Assert.AreEqual("error:(error)", Describe(Call("?:", Hi, one, one)));
        Assert.AreEqual("bytes:6869", Describe(Call("?:", MillerValue.True, Hi, one)));
        Assert.AreEqual("bytes:6869", Describe(Call("?:", MillerValue.False, one, Hi)));
    }

    /// <summary>
    /// A bytes argument is an error before the fold, over which null wins in <c>max</c>; a map's values fold as they are, and
    /// there null beside bytes is an error.
    /// </summary>
    [TestMethod]
    public void MinAndMax_BytesAndNullInACollection_GiveMillersAnswers()
    {
        MillerValue nullThenBytes = MapOf(("p", MillerValue.Null), ("q", Hi));
        MillerValue bytesThenNull = MapOf(("p", Hi), ("q", MillerValue.Null));

        Assert.AreEqual("error:(error)", Describe(Call("max", nullThenBytes)));
        Assert.AreEqual("null:null", Describe(Call("max", bytesThenNull)));
        Assert.AreEqual("null:null", Describe(Call("max", MillerValue.FromArray([MillerValue.Null, Hi]))));
        Assert.AreEqual("null:null", Describe(Call("max", MillerValue.FromArray([Hi, MillerValue.Null]))));
        Assert.AreEqual("error:(error)", Describe(Call("min", nullThenBytes)));
        Assert.AreEqual("error:(error)", Describe(Call("min", bytesThenNull)));
        Assert.AreEqual("error:(error)", Describe(Call("min", MillerValue.FromArray([MillerValue.Null, Hi]))));
    }

    /// <summary>Two maps compare bytes a level down, but any two arrays or maps inside a map are alike; arrays compare arrays inside them.</summary>
    [TestMethod]
    public void Equal_CollectionsHoldingBytes_GivesMillersAnswers()
    {
        MillerValue a = Bytes("a");
        MillerValue b = Bytes("b");
        MillerValue text = MillerValue.FromString("61");

        Assert.AreEqual("bool:true", Equal(ArrayOf(a), ArrayOf(Bytes("a"))));
        Assert.AreEqual("bool:false", Equal(ArrayOf(a), ArrayOf(b)));
        Assert.AreEqual("bool:false", Equal(ArrayOf(a), ArrayOf(text)));
        Assert.AreEqual("bool:false", Equal(ArrayOf(ArrayOf(a)), ArrayOf(ArrayOf(b))));
        Assert.AreEqual("bool:false", Equal(MapOf(("x", a)), MapOf(("x", b))));
        Assert.AreEqual("bool:false", Equal(MapOf(("x", a)), MapOf(("x", text))));
        Assert.AreEqual("bool:true", Equal(MapOf(("x", ArrayOf(a))), MapOf(("x", ArrayOf(b)))));
        Assert.AreEqual("bool:false", Equal(ArrayOf(Bytes(string.Empty)), ArrayOf(MillerValue.Empty)));
    }

    /// <summary>Sorts <c>["6a", bytes("a"), "61", bytes("b"), 1, [], bytes(""), true]</c>; null is <c>sort_collection</c>, and <c>f</c>, <c>c</c> and <c>t</c> go by the hex text.</summary>
    [TestMethod]
    [DataRow(null, "int:1 bool:true string:61 string:6a bytes: bytes:61 bytes:62 array")]
    [DataRow("", "int:1 bool:true string:61 string:6a bytes: bytes:61 bytes:62 array")]
    [DataRow("f", "bytes: int:1 bytes:61 string:61 bytes:62 string:6a array bool:true")]
    [DataRow("c", "bytes: int:1 bytes:61 string:61 bytes:62 string:6a array bool:true")]
    [DataRow("t", "int:1 string:6a string:61 bytes:61 bytes:62 array bytes: bool:true")]
    [DataRow("r", "array bytes:62 bytes:61 bytes: string:6a string:61 bool:true int:1")]
    [DataRow("fr", "bool:true array string:6a bytes:62 bytes:61 string:61 int:1 bytes:")]
    [DataRow("cr", "bool:true array string:6a bytes:62 bytes:61 string:61 int:1 bytes:")]
    [DataRow("tr", "array bytes:62 string:61 bytes:61 string:6a int:1 bytes: bool:true")]
    public void Sort_BytesAmongOtherTypes_GivesMillersOrder(string? flags, string expected)
    {
        MillerValue unsorted = ArrayOf(
            MillerValue.FromString("6a"), Bytes("a"), MillerValue.FromString("61"), Bytes("b"), MillerValue.FromInt(1), ArrayOf(), Bytes(string.Empty), MillerValue.True);

        MillerValue sorted = flags is null ? Call("sort_collection", unsorted) : Call("sort", unsorted, MillerValue.FromString(flags));

        Assert.AreEqual(expected, string.Join(' ', sorted.ArrayValue.Select(Describe)));
    }

    private static MillerValue Bytes(string text) => MillerValue.FromBytes(System.Text.Encoding.UTF8.GetBytes(text));

    private static MillerValue ArrayOf(params MillerValue[] elements) => MillerValue.FromArray(elements);

    private static MillerValue MapOf(params (string Name, MillerValue Value)[] fields)
    {
        MillerMap map = new();
        foreach ((string name, MillerValue value) in fields)
        {
            map.Put(name, value);
        }

        return MillerValue.FromMap(map);
    }

    private static string Equal(MillerValue left, MillerValue right) => Describe(Call("==", left, right));

    private static MillerValue Call(string name, params MillerValue[] arguments) =>
        Registry.Resolve(name, arguments.Length).Implementation!(new MillerFunctionCall(name, arguments, MillerFunctionContextTests.CreateContext()));

    private static string Describe(MillerValue value) =>
        value.Kind is MillerValueKind.Map or MillerValueKind.Array ? value.TypeName : $"{value.TypeName}:{value.OutputText}";
}
