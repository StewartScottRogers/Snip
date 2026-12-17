namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

[TestClass]
public sealed class HigherOrderPartsTests
{
    [TestMethod]
    [DataRow("any", 2)]
    [DataRow("apply", 2)]
    [DataRow("every", 2)]
    [DataRow("fold", 3)]
    [DataRow("reduce", 2)]
    [DataRow("select", 2)]
    [DataRow("sort", 1)]
    [DataRow("sort", 2)]
    public void Register_HigherOrderFunction_ResolvesWithMillersArity(string name, int argumentCount)
    {
        MillerFunctionRegistry registry = new();

        HigherOrderFunctionRegistrar.Register(registry);

        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, registry.Resolve(name, argumentCount).Outcome);
        Assert.HasCount(7, registry.ImplementedNames);
    }

    [TestMethod]
    public void Register_NullRegistry_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => HigherOrderFunctionRegistrar.Register(null!));

    [TestMethod]
    public void Exception_StandardConstructors_KeepTheMessage()
    {
        InvalidOperationException inner = new("inner");

        Assert.AreEqual("mlr: a higher-order function failed.", new HigherOrderFunctionException().Message);
        Assert.AreEqual("m", new HigherOrderFunctionException("m").DescribeFor("f"));
        Assert.AreSame(inner, new HigherOrderFunctionException("m", inner).InnerException);
        Assert.AreEqual(
            "mlr: sort: comparator function returned non-number \"x\".",
            HigherOrderFunctionException.ComparatorReturnedNonNumber("x").Message);
    }

    [TestMethod]
    [DataRow("a", "b", true)]
    [DataRow("b", "a", false)]
    [DataRow("a", "a", true)]
    [DataRow("a1", "a1", true)]
    [DataRow("a1b", "a1", false)]
    [DataRow("a1", "a1b", true)]
    [DataRow("a2", "a10", true)]
    [DataRow("a10", "a2", false)]
    [DataRow("", "a", false)]
    [DataRow("a", "", false)]
    [DataRow("1x", "1", false)]
    [DataRow("99999999999999999999", "100000000000000000000", false)]
    public void NaturalStringOrder_Precedes_MatchesNatsort(string left, string right, bool expected) =>
        Assert.AreEqual(expected, NaturalStringOrder.Precedes(left, right));

    [TestMethod]
    [DataRow("1.5", 1.5)]
    [DataRow("-inf", double.NegativeInfinity)]
    [DataRow("+Infinity", double.PositiveInfinity)]
    [DataRow("1e5", 100000.0)]
    public void GoFloatParser_GoForms_Parse(string text, double expected)
    {
        Assert.IsTrue(GoFloatParser.TryParse(text, out double value));
        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void GoFloatParser_NaN_Parses()
    {
        Assert.IsTrue(GoFloatParser.TryParse("NaN", out double value));
        Assert.IsTrue(double.IsNaN(value));
    }

    [TestMethod]
    [DataRow(" 7")]
    [DataRow("abc")]
    [DataRow("1e400")]
    [DataRow("--inf")]
    [DataRow("")]
    public void GoFloatParser_OtherText_DoesNotParse(string text) =>
        Assert.IsFalse(GoFloatParser.TryParse(text, out _));

    [TestMethod]
    public void MillerCollation_RanksTypesAsMiller()
    {
        MillerValue[] ascending =
        [
            MillerValue.FromInt(1), MillerValue.FromFloat(1.5), MillerValue.False, MillerValue.True, MillerValue.Empty,
            MillerValue.FromString("a"), MillerValue.FromArray([]), MillerValue.FromMap(new MillerMap()), MillerValue.Error, MillerValue.Absent,
        ];

        for (int index = 1; index < ascending.Length; index++)
        {
            Assert.AreEqual(-1, MillerCollation.Compare(ascending[index - 1], ascending[index]), index.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.AreEqual(1, MillerCollation.Compare(ascending[index], ascending[index - 1]));
        }

        Assert.AreEqual(0, MillerCollation.Compare(MillerValue.Error, MillerValue.Error));
        Assert.AreEqual(0, MillerCollation.Compare(MillerValue.FromFloat(2), MillerValue.FromInt(2)));
        Assert.AreEqual(1, MillerCollation.Compare(MillerValue.FromFloat(2.5), MillerValue.FromInt(2)));
    }

    [TestMethod]
    public void MillerValueText_EscapesControlCharactersInJsonStrings() =>
        Assert.AreEqual(
            "[\"q\\\"b\\\\s\\n\\r\\t\\b\\f\\u0001\", true, (error)]",
            MillerValueText.Describe(MillerValue.FromArray([MillerValue.FromString("q\"b\\s\n\r\t\b\f\u0001"), MillerValue.True, MillerValue.Error])));

    [TestMethod]
    public void GoSliceSorter_LimitZero_HeapSorts()
    {
        int[] items = [.. Enumerable.Range(0, 40).Select(index => (index * 17) % 40)];

        GoSliceSorter<int>.Sort(items, (left, right) => left < right, 0);

        CollectionAssert.AreEqual(Enumerable.Range(0, 40).ToArray(), items);
    }

    [TestMethod]
    public void GoSliceSorter_ShapedInputs_Sort()
    {
        foreach (int[] items in ShapedInputs())
        {
            int[] expected = [.. items.Order()];

            GoSliceSorter<int>.Sort(items, (left, right) => left < right);

            CollectionAssert.AreEqual(expected, items);
        }
    }

    private static IEnumerable<int[]> ShapedInputs()
    {
        yield return [.. Enumerable.Range(0, 200).Reverse()];
        yield return [.. Enumerable.Range(0, 200)];
        yield return [.. Enumerable.Range(0, 200).Select(index => index == 100 ? -1 : index)];
        yield return [.. Enumerable.Range(0, 200).Select(index => index == 130 ? -1 : index)];
        yield return [.. Enumerable.Range(0, 200).Select(index => index % 3)];
        yield return [.. Enumerable.Range(0, 300).Select(index => (index * 7919) % 101)];
        yield return [.. Enumerable.Range(0, 300).Select(index => index < 290 ? 0 : 300 - index)];
        yield return [.. Enumerable.Range(0, 100).Select(index => index % 2 == 0 ? index : 100 - index)];
    }
}
