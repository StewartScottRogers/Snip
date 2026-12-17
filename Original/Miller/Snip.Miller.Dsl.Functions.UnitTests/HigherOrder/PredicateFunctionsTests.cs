using static Snip.Miller.Dsl.Functions.HigherOrderFunctions.HigherOrderCalls;

namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0.</summary>
[TestClass]
public sealed class PredicateFunctionsTests
{
    [TestMethod]
    public void Select_Array_KeepsElementsThePredicateIsTrueOf() =>
        Assert.AreEqual("[2, 4]", PrintWith("select", Ints(1, 2, 3, 4), arguments => MillerValue.FromBoolean(arguments[0].IntValue % 2 == 0)));

    [TestMethod]
    public void Select_Map_KeepsEntriesThePredicateIsTrueOf() =>
        Assert.AreEqual(
            Lines("{", "  \"b\": 2", "}"),
            PrintWith("select", Map(("a", I(1)), ("b", I(2))), arguments => MillerValue.FromBoolean(arguments[1].IntValue > 1)));

    [TestMethod]
    [DataRow("any")]
    [DataRow("every")]
    [DataRow("select")]
    public void PredicateFunction_NonCollection_GivesError(string name) =>
        Assert.AreEqual("(error)", PrintWith(name, I(5), _ => MillerValue.True));

    [TestMethod]
    public void Select_PredicateReturnsNonBoolean_StopsMiller()
    {
        Assert.AreEqual("mlr: select: function returned non-boolean \"true\".", FailureOf(() => PrintWith("select", Ints(1), _ => S("true"))));
        Assert.AreEqual("mlr: select: function returned non-boolean \"1\".", FailureOf(() => PrintWith("select", Ints(1), _ => I(1))));
        Assert.AreEqual("mlr: select: function returned non-boolean \"(absent)\".", FailureOf(() => PrintWith("select", Ints(1), _ => MillerValue.Absent)));
        Assert.AreEqual("mlr: select: function returned non-boolean \"1\".", FailureOf(() => PrintWith("select", Map(("a", I(1))), _ => I(1))));
    }

    [TestMethod]
    public void Any_StopsAtTheFirstTrue()
    {
        int calls = 0;

        Assert.AreEqual("true", PrintWith("any", Ints(1, 2, 3), arguments => MillerValue.FromBoolean(++calls > 0 && arguments[0].IntValue == 2)));
        Assert.AreEqual(2, calls);
        Assert.AreEqual("false", PrintWith("any", Ints(), _ => MillerValue.True));
        Assert.AreEqual("true", PrintWith("any", Map(("a", I(1))), arguments => MillerValue.FromBoolean(arguments[1].IntValue == 1)));
    }

    [TestMethod]
    public void Every_StopsAtTheFirstFalse()
    {
        Assert.AreEqual("true", PrintWith("every", Ints(1, 2, 3), arguments => MillerValue.FromBoolean(arguments[0].IntValue > 0)));
        Assert.AreEqual("true", PrintWith("every", Ints(), _ => MillerValue.False));
        Assert.AreEqual("false", PrintWith("every", Map(("a", I(1)), ("b", I(0))), arguments => MillerValue.FromBoolean(arguments[1].IntValue == 1)));
    }

    [TestMethod]
    public void AnyAndEvery_PredicateReturnsNonBoolean_StopsMiller()
    {
        Assert.AreEqual("mlr: any: function returned non-boolean \"2\".", FailureOf(() => PrintWith("any", Ints(1), _ => I(2))));
        Assert.AreEqual("mlr: every: function returned non-boolean \"no\".", FailureOf(() => PrintWith("every", Ints(1), _ => S("no"))));
    }

    [TestMethod]
    [DataRow("absent")]
    [DataRow("float")]
    [DataRow("string")]
    [DataRow("empty")]
    [DataRow("array")]
    [DataRow("map")]
    [DataRow("bool")]
    [DataRow("int")]
    public void Any_SecondArgumentNotAFunction_StopsMillerNamingItsType(string typeName)
    {
        MillerValue second = typeName switch
        {
            "absent" => MillerValue.Absent,
            "float" => F(1.5),
            "string" => S("abc"),
            "empty" => MillerValue.Empty,
            "array" => Ints(1),
            "map" => Map(),
            "bool" => MillerValue.True,
            _ => I(3),
        };

        Assert.AreEqual($"mlr: any: second argument must be a function; got {typeName}.", FailureOf(() => Print("any", Ints(1), second)));
    }

    [TestMethod]
    public void Select_SecondArgumentNotAFunctionOnMap_StopsMiller() =>
        Assert.AreEqual("mlr: select: second argument must be a function; got int.", FailureOf(() => Print("select", Map(), I(3))));
}
