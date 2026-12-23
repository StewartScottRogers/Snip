using Snip.Miller.Dsl.Functions.TypingFunctions;

namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// What the typing, cast, dot, regex match, split, counting, modular and <c>logifit</c> functions give for JSON null, measured
/// with mlr 6.24.0: <c>mlr --ijson put -q 'print typeof(int($g)); print int($g)'</c> on a record whose <c>g</c> is <c>null</c>.
/// Each row of a two-argument test lists the answers beside 3, 2.5, true, empty, "null", "n", [1], {"y":1}, an error,
/// absent, the bytes of "ab", [null], {"z":null} and null.
/// </summary>
[TestClass]
public sealed class NullArgumentTests
{
    private const string AllNull = "null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null";

    private const string AllErrors = "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)";

    private const string NullUnlessErrorOrAbsent = "null:null | null:null | null:null | null:null | null:null | null:null | null:null | null:null | error:(error) | absent: | null:null | null:null | null:null | null:null";

    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    private static readonly MillerValue Two = MillerValue.FromInt(2);

    private static readonly MillerValue[] Operands =
    [
        MillerValue.FromInt(3), MillerValue.FromFloat(2.5), MillerValue.True, MillerValue.Empty, MillerValue.FromString("null"), MillerValue.FromString("n"),
        ArrayOf(MillerValue.FromInt(1)), MapOf(("y", MillerValue.FromInt(1))), MillerValue.Error, MillerValue.Absent,
        MillerValue.FromBytes("ab"u8.ToArray()), ArrayOf(MillerValue.Null), MapOf(("z", MillerValue.Null)), MillerValue.Null,
    ];

    [TestMethod]
    [DataRow("absent", false)]
    [DataRow("array", false)]
    [DataRow("bool", false)]
    [DataRow("boolean", false)]
    [DataRow("bytes", false)]
    [DataRow("empty", false)]
    [DataRow("empty_map", false)]
    [DataRow("error", false)]
    [DataRow("float", false)]
    [DataRow("int", false)]
    [DataRow("map", false)]
    [DataRow("nonempty_map", false)]
    [DataRow("not_array", true)]
    [DataRow("not_empty", true)]
    [DataRow("not_map", true)]
    [DataRow("not_null", false)]
    [DataRow("null", true)]
    [DataRow("numeric", false)]
    [DataRow("present", true)]
    [DataRow("string", false)]
    public void IsAndAsserting_Null_GiveMillersAnswers(string check, bool holds)
    {
        Assert.AreEqual(holds ? "bool:true" : "bool:false", Evaluate("is_" + check, MillerValue.Null));
        if (holds)
        {
            Assert.AreEqual("null:null", Evaluate("asserting_" + check, MillerValue.Null));
            return;
        }

        MillerTypeAssertionException failure = Assert.ThrowsExactly<MillerTypeAssertionException>(() => Evaluate("asserting_" + check, MillerValue.Null));
        string reportedName = check == "nonempty_map" ? "non_empty_map" : check;
        Assert.AreEqual($"mlr: is_{reportedName} type-assertion failed", failure.Message);
    }

    [TestMethod]
    public void IsNan_Null_GivesFalse() => Assert.AreEqual("bool:false", Evaluate("is_nan", MillerValue.Null));

    [TestMethod]
    public void IsNullAndIsNotNull_CollectionHoldingNull_SeeTheCollection()
    {
        foreach (MillerValue collection in new[] { ArrayOf(MillerValue.Null), MapOf(("z", MillerValue.Null)) })
        {
            Assert.AreEqual("bool:false", Evaluate("is_null", collection));
            Assert.AreEqual("bool:true", Evaluate("is_not_null", collection));
        }
    }

    [TestMethod]
    [DataRow("int", "null:null")]
    [DataRow("float", "null:null")]
    [DataRow("boolean", "null:null")]
    [DataRow("bytes", "null:null")]
    [DataRow("hexfmt", "null:null")]
    [DataRow("string", "string:null")]
    public void Cast_Null_GivesMillersAnswer(string name, string expected) =>
        Assert.AreEqual(expected, Evaluate(name, MillerValue.Null));

    [TestMethod]
    [DataRow("int")]
    [DataRow("float")]
    [DataRow("boolean")]
    [DataRow("bytes")]
    public void Cast_CollectionHoldingNull_GivesAnError(string name)
    {
        Assert.AreEqual("error:(error)", Evaluate(name, ArrayOf(MillerValue.Null)));
        Assert.AreEqual("error:(error)", Evaluate(name, MapOf(("z", MillerValue.Null))));
    }

    [TestMethod]
    [DataRow("int", "null:null | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error)")]
    [DataRow(".", "string:3 | string:2.5 | string:true | empty: | string:null | string:n | absent: | absent: | error:(error) | null:null | bytes:6162 | absent: | absent: | null:null")]
    [DataRow("=~", AllNull)]
    [DataRow("!=~", AllNull)]
    [DataRow("splita", AllNull)]
    [DataRow("splitax", AllNull)]
    [DataRow("splitnv", AllErrors)]
    [DataRow("splitnvx", AllErrors)]
    public void Call_NullFirst_GivesMillersAnswers(string name, string expected) =>
        Assert.AreEqual(expected, AnswersFor(operand => Evaluate(name, MillerValue.Null, operand)));

    [TestMethod]
    [DataRow("int", AllErrors)]
    [DataRow(".", "int:3 | float:2.5 | bool:true | empty: | string:null | string:n | error:(error) | absent: | error:(error) | null:null | bytes:6162 | error:(error) | absent: | null:null")]
    [DataRow("=~", NullUnlessErrorOrAbsent)]
    [DataRow("!=~", NullUnlessErrorOrAbsent)]
    [DataRow("splita", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error) | error:(error) | error:(error) | null:null")]
    [DataRow("splitax", "error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | error:(error) | absent: | error:(error) | error:(error) | error:(error) | null:null")]
    [DataRow("splitnv", AllErrors)]
    [DataRow("splitnvx", AllErrors)]
    public void Call_NullSecond_GivesMillersAnswers(string name, string expected) =>
        Assert.AreEqual(expected, AnswersFor(operand => Evaluate(name, operand, MillerValue.Null)));

    /// <summary>Measured with 2 and 5 as the other arguments: the first null, error or absent argument is the answer.</summary>
    [TestMethod]
    [DataRow("madd")]
    [DataRow("msub")]
    [DataRow("mmul")]
    [DataRow("mexp")]
    [DataRow("logifit")]
    public void ThreeNumberFunction_NullInEachArgument_GivesTheFirstNullErrorOrAbsent(string name)
    {
        MillerValue five = MillerValue.FromInt(5);

        Assert.AreEqual(AllNull, AnswersFor(operand => Evaluate(name, MillerValue.Null, operand, five)));
        Assert.AreEqual(AllNull, AnswersFor(operand => Evaluate(name, MillerValue.Null, Two, operand)));
        Assert.AreEqual(AllNull, AnswersFor(operand => Evaluate(name, Two, MillerValue.Null, operand)));
        Assert.AreEqual(NullUnlessErrorOrAbsent, AnswersFor(operand => Evaluate(name, operand, MillerValue.Null, five)));
        Assert.AreEqual(NullUnlessErrorOrAbsent, AnswersFor(operand => Evaluate(name, operand, Two, MillerValue.Null)));
        Assert.AreEqual(NullUnlessErrorOrAbsent, AnswersFor(operand => Evaluate(name, Two, operand, MillerValue.Null)));
    }

    [TestMethod]
    [DataRow("splitkv")]
    [DataRow("splitkvx")]
    public void SplitToPairs_NullInEachArgument_GivesAnError(string name)
    {
        MillerValue comma = MillerValue.FromString(",");
        MillerValue pair = MillerValue.FromString("a=1");

        Assert.AreEqual(AllErrors, AnswersFor(operand => Evaluate(name, MillerValue.Null, operand, comma)));
        Assert.AreEqual(AllErrors, AnswersFor(operand => Evaluate(name, pair, MillerValue.Null, operand)));
        Assert.AreEqual(AllErrors, AnswersFor(operand => Evaluate(name, pair, operand, MillerValue.Null)));
    }

    /// <summary>Measured: <c>print $g . 0x10; print 1 . $g . 2; print typeof(1 . $g . $g)</c> gives 0x10, 12 and int.</summary>
    [TestMethod]
    public void Dot_NullBesideNumbers_KeepsTheirText()
    {
        Assert.AreEqual("string:0x10", Evaluate(".", MillerValue.Null, MillerValue.InferFromText("0x10")));
        Assert.AreEqual("int:0x10", Evaluate(".", MillerValue.InferFromText("0x10"), MillerValue.Null));
    }

    /// <summary>Measured: a null operand leaves no captures, so <c>"\1"</c> in a later string stays as written.</summary>
    [TestMethod]
    public void Match_NullOperand_LeavesNoCaptures()
    {
        MillerValue text = MillerValue.FromString("n");

        Assert.IsNull(BooleanFunctions.RegexMatchFunctions.Match(MillerValue.Null, text).Captures);
        Assert.IsNull(BooleanFunctions.RegexMatchFunctions.Match(text, MillerValue.Null).Captures);
        Assert.IsNull(BooleanFunctions.RegexMatchFunctions.DoesNotMatch(MillerValue.Null, text).Captures);
        Assert.IsNull(BooleanFunctions.RegexMatchFunctions.DoesNotMatch(text, MillerValue.Null).Captures);
    }

    /// <summary>Measured: <c>null_count([5,null,"b",true,"",[1],{"y":2},2.5,null])</c> is 3; a null inside a nested collection and the string "null" are not counted.</summary>
    [TestMethod]
    public void NullCount_Nulls_CountsThemBesideEmptyValues()
    {
        MillerValue one = MillerValue.FromInt(1);
        MillerValue mixed = ArrayOf(MillerValue.FromInt(5), MillerValue.Null, MillerValue.FromString("b"), MillerValue.True, MillerValue.Empty, ArrayOf(one), MapOf(("y", Two)), MillerValue.FromFloat(2.5), MillerValue.Null);

        Assert.AreEqual("int:3", Evaluate("null_count", mixed));
        Assert.AreEqual("int:1", Evaluate("null_count", MapOf(("p", MillerValue.Null), ("q", ArrayOf(MillerValue.Null)))));
        Assert.AreEqual("int:0", Evaluate("null_count", ArrayOf(ArrayOf(MillerValue.Null))));
        Assert.AreEqual("int:1", Evaluate("null_count", ArrayOf(MillerValue.FromString("null"), MillerValue.Null)));
        Assert.AreEqual("error:(error)", Evaluate("null_count", MillerValue.Null));
    }

    private static MillerValue ArrayOf(params MillerValue[] elements) => MillerValue.FromArray([.. elements]);

    private static MillerValue MapOf(params (string Name, MillerValue Value)[] fields)
    {
        MillerMap map = new();
        foreach ((string name, MillerValue value) in fields)
        {
            map.Put(name, value);
        }

        return MillerValue.FromMap(map);
    }

    private static string AnswersFor(Func<MillerValue, string> evaluate) => string.Join(" | ", Operands.Select(evaluate));

    private static string Evaluate(string name, params MillerValue[] arguments)
    {
        MillerValue result = Registry.Resolve(name, arguments.Length).Implementation!(new MillerFunctionCall(name, arguments, MillerFunctionContextTests.CreateContext()));
        return $"{result.TypeName}:{(result.Kind == MillerValueKind.Bytes ? MillerValueText.Format(result) : result.OutputText)}";
    }
}
