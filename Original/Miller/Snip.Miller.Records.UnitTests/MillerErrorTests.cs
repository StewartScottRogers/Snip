namespace Snip.Miller.Records;

/// <summary>The wordings of an error's reason, as the pinned mlr 6.24.0 printed them with <c>-x</c>, and that nothing is worded without it.</summary>
[TestClass]
public sealed class MillerErrorTests
{
    private static readonly MillerValue Text = MillerValue.FromString("x");

    [TestMethod]
    public void EveryMethod_ReasonsNotKept_GivesTheOneErrorValueWithoutAReason()
    {
        Assert.AreSame(MillerValue.Error, MillerError.Because("a"));
        Assert.AreSame(MillerValue.Error, MillerError.Because($"a {Text}"));
        Assert.AreSame(MillerValue.Error, MillerError.UnacceptableTypes("abs", Text));
        Assert.AreSame(MillerValue.Error, MillerError.NeededType("system", Text, "string"));
        Assert.AreSame(MillerValue.Error, MillerError.UnacceptableValue("int", Text));
        Assert.IsNull(MillerValue.Error.ErrorReason);
        Assert.IsNull(Text.ErrorReason);
    }

    [TestMethod]
    public void UnacceptableTypes_OneOrMoreArguments_NamesEachTypeAndValue()
    {
        AssertReason("abs: unacceptable type string with value \"x\"", () => MillerError.UnacceptableTypes("abs", Text));
        AssertReason("+: unacceptable types int, string with values 1, \"x\"", () => MillerError.UnacceptableTypes("+", MillerValue.FromInt(1), Text));
        AssertReason(
            "strfntime_local: unacceptable types empty, absent, error with values \"\", (absent), (error)",
            () => MillerError.UnacceptableTypes("strfntime_local", MillerValue.Empty, MillerValue.Absent, MillerValue.Error));
    }

    [TestMethod]
    public void NeededType_Argument_NamesItsValueItsTypeAndTheNeededOne() =>
        AssertReason("system: unacceptable value 3 with type int; needed type string", () => MillerError.NeededType("system", MillerValue.FromInt(3), "string"));

    [TestMethod]
    public void UnacceptableValue_Text_IsQuotedWithoutEscaping() =>
        AssertReason("int: unacceptable value \"a\"b\\\n\t\u0001\" with type string", () => MillerError.UnacceptableValue("int", MillerValue.FromString("a\"b\\\n\t\u0001")));

    [TestMethod]
    public void Because_TextWithHoles_WritesNamesNumbersAndValues() =>
        AssertReason("mexp: got -12 from [1, 2]", () => MillerError.Because($"{"mexp"}: got {-12L} from {MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromInt(2)])}"));

    [TestMethod]
    public void Because_FixedText_IsTheReason() => AssertReason("exec: zero-length input given", () => MillerError.Because("exec: zero-length input given"));

    /// <summary>An error that is copied keeps its reason, and the reason does not change with a map it named.</summary>
    [TestMethod]
    public void ErrorReason_MapChangedAfterwardsAndErrorCopied_IsKept()
    {
        using MillerErrorReasons reasons = MillerErrorReasons.StartRun();
        reasons.AreKept = true;
        MillerMap map = new();
        MillerValue error = MillerError.UnacceptableTypes("int", MillerValue.FromMap(map));
        map.Put("a", Text);

        Assert.AreEqual("int: unacceptable type map with value {}", error.DeepCopy().ErrorReason);
    }

    private static void AssertReason(string expected, Func<MillerValue> make)
    {
        using MillerErrorReasons reasons = MillerErrorReasons.StartRun();
        reasons.AreKept = true;
        MillerValue error = make();

        Assert.AreEqual(expected, error.ErrorReason);
        Assert.AreEqual(MillerValueKind.Error, error.Kind);
        Assert.AreEqual("(error)", error.OutputText);
    }
}
