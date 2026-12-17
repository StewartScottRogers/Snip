using static Snip.Miller.Dsl.Functions.HigherOrderFunctions.HigherOrderCalls;

namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0.</summary>
[TestClass]
public sealed class ApplyAndAccumulateTests
{
    private static readonly MillerFunctionCallback Square = arguments => I(arguments[0].IntValue * arguments[0].IntValue);
    private static readonly MillerFunctionCallback Sum = arguments => I(arguments[0].IntValue + arguments[1].IntValue);
    private static readonly MillerFunctionCallback SumEntries = arguments => Map(("s", I(arguments[1].IntValue + arguments[3].IntValue)));

    [TestMethod]
    public void Apply_Array_MapsEachElement()
    {
        Assert.AreEqual("[1, 4, 9]", PrintWith("apply", Ints(1, 2, 3), Square));
        Assert.AreEqual("[]", PrintWith("apply", Ints(), Square));
    }

    [TestMethod]
    public void Apply_Map_MapsEachEntryToItsReturnedPair() =>
        Assert.AreEqual(
            Lines("{", "  \"A\": 10,", "  \"B\": 20", "}"),
            PrintWith("apply", Map(("a", I(1)), ("b", I(2))), arguments => Map((arguments[0].OutputText.ToUpperInvariant(), I(arguments[1].IntValue * 10)))));

    [TestMethod]
    public void Apply_NonCollection_GivesError()
    {
        Assert.AreEqual("(error)", PrintWith("apply", I(3), Square));
        Assert.AreEqual("(error)", PrintWith("apply", MillerValue.Absent, Square));
        Assert.AreEqual("(error)", PrintWith("apply", MillerValue.Empty, Square));
        Assert.AreEqual("(error)", Print("apply", I(3), I(3)));
    }

    [TestMethod]
    public void Apply_FunctionReturnsAbsent_StopsMiller() =>
        Assert.AreEqual(
            "mlr: apply: second-argument function must return a value; got \"(absent)\".",
            FailureOf(() => PrintWith("apply", Ints(1, 2), _ => MillerValue.Absent)));

    [TestMethod]
    public void Apply_MapFunctionReturnsNoSinglePair_StopsMillerShowingTheValue()
    {
        const string Prefix = "mlr: apply: second-argument function must return single-element map; got \"";
        Assert.AreEqual(Prefix + "3\".", FailureOf(() => PrintWith("apply", Map(("a", I(1))), _ => I(3))));
        Assert.AreEqual(Prefix + "{}\".", FailureOf(() => PrintWith("apply", Map(("a", I(1))), _ => Map())));
        Assert.AreEqual(Prefix + "[]\".", FailureOf(() => PrintWith("apply", Map(("a", I(1))), _ => Ints())));
        Assert.AreEqual(Prefix + "a\"b\".", FailureOf(() => PrintWith("apply", Map(("a", I(1))), _ => S("a\"b"))));
        Assert.AreEqual(
            Prefix + Lines("[", "  1,", "  [2, 3]", "]") + "\".",
            FailureOf(() => PrintWith("apply", Map(("a", I(1))), _ => Array(I(1), Ints(2, 3)))));
        Assert.AreEqual(
            Prefix + Lines("{", "  \"x\": 1,", "  \"y\": [", "    1,", "    {", "      \"q\": 2.50", "    }", "  ]", "}") + "\".",
            FailureOf(() => PrintWith("apply", Map(("a", I(1))), _ => Map(("x", I(1)), ("y", Array(I(1), Map(("q", MillerValue.InferFromText("2.50")))))))));
    }

    [TestMethod]
    public void Apply_SecondArgumentNotAFunction_StopsMiller() =>
        Assert.AreEqual("mlr: apply: second argument must be a function; got int.", FailureOf(() => Print("apply", Ints(1), I(3))));

    [TestMethod]
    public void Reduce_Array_FoldsFromTheFirstElement()
    {
        Assert.AreEqual("10", PrintWith("reduce", Ints(1, 2, 3, 4), Sum));
        Assert.AreEqual("[]", PrintWith("reduce", Ints(), Sum));
        Assert.AreEqual("5", PrintWith("reduce", Ints(5), _ => MillerValue.Absent));
    }

    [TestMethod]
    public void Reduce_Map_FoldsFromTheFirstEntry()
    {
        Assert.AreEqual(Lines("{", "  \"s\": 6", "}"), PrintWith("reduce", Map(("a", I(1)), ("b", I(2)), ("c", I(3))), SumEntries));
        Assert.AreEqual("{}", PrintWith("reduce", Map(), SumEntries));
        Assert.AreEqual(Lines("{", "  \"a\": 1", "}"), PrintWith("reduce", Map(("a", I(1))), SumEntries));
    }

    [TestMethod]
    public void Reduce_BadResults_StopMillerUnderMillersNames()
    {
        Assert.AreEqual(
            "mlr: apply: second-argument function must return a value; got \"(absent)\".",
            FailureOf(() => PrintWith("reduce", Ints(1, 2), _ => MillerValue.Absent)));
        Assert.AreEqual(
            "mlr: reduce: second-argument function must return single-element map; got \"1\".",
            FailureOf(() => PrintWith("reduce", Map(("a", I(1)), ("b", I(2))), _ => I(1))));
    }

    [TestMethod]
    public void Reduce_NonCollection_GivesError() =>
        Assert.AreEqual("(error)", PrintWith("reduce", S("x"), Sum));

    [TestMethod]
    public void Fold_Array_FoldsFromTheInitialValue()
    {
        Assert.AreEqual("16", PrintWith("fold", Ints(1, 2, 3), Sum, I(10)));
        Assert.AreEqual("10", PrintWith("fold", Ints(), Sum, I(10)));
    }

    [TestMethod]
    public void Fold_Map_FoldsFromTheInitialPair()
    {
        Assert.AreEqual(Lines("{", "  \"s\": 103", "}"), PrintWith("fold", Map(("a", I(1)), ("b", I(2))), SumEntries, Map(("s", I(100)))));
        Assert.AreEqual(string.Empty, PrintWith("fold", Map(), SumEntries, Map(("s", I(100)))));
    }

    [TestMethod]
    public void Fold_BadAccumulatorsAndResults_StopMillerUnderMillersNames()
    {
        Assert.AreEqual(
            "mlr: reduce: accumulator value must be a single-element map; got \"3\".",
            FailureOf(() => PrintWith("fold", Map(("a", I(1))), SumEntries, I(3))));
        Assert.AreEqual(
            "mlr: apply: second-argument function must return a value; got \"(absent)\".",
            FailureOf(() => PrintWith("fold", Ints(1), _ => MillerValue.Absent, I(0))));
        Assert.AreEqual(
            "mlr: reduce: second-argument function must return single-element map; got \"1\".",
            FailureOf(() => PrintWith("fold", Map(("a", I(1))), _ => I(1), Map(("s", I(0))))));
    }

    [TestMethod]
    public void Fold_NonCollection_GivesError() =>
        Assert.AreEqual("(error)", PrintWith("fold", I(1), Sum, I(0)));
}
