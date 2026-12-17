using static Snip.Miller.Dsl.Functions.BooleanFunctions.BooleanTestValues;

namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0 (<c>error</c> stands
/// for <c>!1</c>). A regex literal reaches the function with its quotes, as the evaluator passes it.
/// </summary>
[TestClass]
public sealed class RegexMatchFunctionsTests
{
    [TestMethod]
    [DataRow("\"abc\"", "\"b\"", "true")]
    [DataRow("\"abc\"", "\"x\"", "false")]
    [DataRow("\"abc\"", "\"\"B\"i\"", "true")]
    [DataRow("\"abc\"", "\"^a.c$\"", "true")]
    [DataRow("1", "1", "(error)")]
    [DataRow("123", "\"2\"", "true")]
    [DataRow("absent", "\"a\"", "absent")]
    [DataRow("\"a\"", "absent", "absent")]
    [DataRow("\"\"", "\"\"", "true")]
    [DataRow("\"abc\"", "\"\"", "true")]
    [DataRow("true", "\"t\"", "true")]
    [DataRow("1.5", "\"\\.\"", "true")]
    [DataRow("\"\"", "\"a\"", "false")]
    [DataRow("error", "\"a\"", "(error)")]
    [DataRow("\"a\"", "error", "(error)")]
    [DataRow("\"abc\"", "\"/b/\"", "true")]
    [DataRow("\"abc\"", "\"/B/i\"", "true")]
    [DataRow("\"abc\"", "\"\"b\"\"", "true")]
    public void Match_Operands_GiveMillersAnswer(string input, string regex, string expected)
    {
        Assert.AreEqual(expected, Show(RegexMatchFunctions.Match(Read(input), Read(regex)).Value));
    }

    [TestMethod]
    [DataRow("\"abc\"", "\"b\"", "false")]
    [DataRow("\"abc\"", "\"x\"", "true")]
    [DataRow("absent", "\"a\"", "absent")]
    [DataRow("\"a\"", "1", "(error)")]
    [DataRow("\"\"", "\"b\"", "true")]
    public void DoesNotMatch_Operands_GiveMillersAnswer(string input, string regex, string expected)
    {
        Assert.AreEqual(expected, Show(RegexMatchFunctions.DoesNotMatch(Read(input), Read(regex)).Value));
    }

    [TestMethod]
    public void Match_Matching_GivesTenCapturesWithEmptyForGroupsThatDidNotTakePart()
    {
        MillerRegexMatchResult result = RegexMatchFunctions.Match(MillerValue.FromString("ab"), MillerValue.FromString("(x)?(b)"));

        Assert.AreSequenceEqual(["b", "", "b", "", "", "", "", "", "", ""], result.Captures!);
    }

    [TestMethod]
    public void Match_NotMatching_GivesTenEmptyCaptures()
    {
        MillerRegexMatchResult result = RegexMatchFunctions.DoesNotMatch(MillerValue.FromString("ab"), MillerValue.FromString("(z)"));

        Assert.AreEqual(MillerValue.True, result.Value);
        Assert.AreSequenceEqual(["", "", "", "", "", "", "", "", "", ""], result.Captures!);
    }

    [TestMethod]
    public void Match_NoMatchTried_GivesNoCaptures()
    {
        Assert.IsNull(RegexMatchFunctions.Match(MillerValue.Absent, MillerValue.FromString("a")).Captures);
        Assert.IsNull(RegexMatchFunctions.Match(MillerValue.FromString("a"), Int(1)).Captures);
    }

    [TestMethod]
    public void Match_Collections_MatchTheirJsonText()
    {
        Assert.AreEqual(MillerValue.True, RegexMatchFunctions.Match(Map(("a", Int(1))), MillerValue.FromString("a")).Value);
        Assert.AreEqual(MillerValue.False, RegexMatchFunctions.Match(Map(), MillerValue.FromString("a")).Value);
        Assert.AreEqual(MillerValue.True, RegexMatchFunctions.Match(Array(Int(1)), MillerValue.FromString("1")).Value);
        Assert.AreEqual(MillerValue.Error, RegexMatchFunctions.Match(MillerValue.FromString("a"), Map()).Value);
    }

    [TestMethod]
    public void Match_RegexThatDoesNotParse_ThrowsMillersMessage()
    {
        MillerRegexParseException exception = Assert.ThrowsExactly<MillerRegexParseException>(
            () => RegexMatchFunctions.Match(MillerValue.FromString("x"), MillerValue.FromString("[")));

        Assert.AreEqual("mlr: error parsing regexp: missing closing ]: `[`", exception.Message);
    }

    [TestMethod]
    public void Match_NullOperand_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => RegexMatchFunctions.Match(null!, MillerValue.Empty));
        Assert.ThrowsExactly<ArgumentNullException>(() => RegexMatchFunctions.Match(MillerValue.Empty, null!));
    }
}
