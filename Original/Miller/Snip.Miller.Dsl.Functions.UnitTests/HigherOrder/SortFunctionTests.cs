using static Snip.Miller.Dsl.Functions.HigherOrderFunctions.HigherOrderCalls;

namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print sort(...)}'</c> on mlr 6.24.0.</summary>
[TestClass]
public sealed class SortFunctionTests
{
    private const string SeventyLetters =
        "a c A C b d B a c A C b d B a c A C b d B a c A C b d B a c A C b d B a c A C b d B a c A C b d B a c A C b d B a c A C b d B a c A C b d B";

    private const string SeventyLettersCaseFolded =
        "a A A a A a A a a A A a A a a a A A a A B B B b B b b B b b B B b b B B B b b b c C C c C C c C c c c c C c c C C C c C d d d d d d d d d d";

    [TestMethod]
    [DataRow("", "[1, 2, 3, 4, 5]")]
    [DataRow("r", "[5, 4, 3, 2, 1]")]
    [DataRow("xyz", "[1, 2, 3, 4, 5]")]
    public void Sort_IntArrayWithFlags_SortsNumerically(string flags, string expected) =>
        Assert.AreEqual(expected, Print("sort", Ints(5, 2, 3, 1, 4), S(flags)));

    [TestMethod]
    public void Sort_IntArrayAlone_SortsNumerically() =>
        Assert.AreEqual("[1, 2, 3]", Print("sort", Ints(3, 1, 2)));

    [TestMethod]
    public void Sort_MixedTypes_NumbersThenBooleansThenStringsThenCollections() =>
        Assert.AreEqual(
            Lines("[", "  1,", "  2.5,", "  true,", "  \"\",", "  \"B\",", "  \"a\",", "  [1],", "  {}", "]"),
            Print("sort", Array(I(1), S("a"), MillerValue.True, F(2.5), MillerValue.Empty, Map(), Ints(1), S("B"))));

    [TestMethod]
    [DataRow("", "[-2, 1, 1.5, false, true, \"abc\"]")]
    [DataRow("r", "[\"abc\", true, false, 1.5, 1, -2]")]
    public void Sort_NumbersAndBooleans_CollateAcrossTypes(string flags, string expected) =>
        Assert.AreEqual(expected, Print("sort", Array(F(1.5), I(1), S("abc"), MillerValue.True, MillerValue.False, I(-2)), S(flags)));

    [TestMethod]
    [DataRow("t", "a5,a10,a2,A1", "[\"A1\", \"a2\", \"a5\", \"a10\"]")]
    [DataRow("c", "b,A,a,B", "[\"A\", \"a\", \"b\", \"B\"]")]
    [DataRow("f", "b,A,a,B", "[\"A\", \"B\", \"a\", \"b\"]")]
    [DataRow("cr", "b,A,a,B", "[\"b\", \"B\", \"A\", \"a\"]")]
    [DataRow("t", ",a,", "[\"\", \"a\", \"\"]")]
    [DataRow("t", "x10y2,x10y10,x9", "[\"x9\", \"x10y2\", \"x10y10\"]")]
    public void Sort_StringArrayWithFlags_SortsByTheFlag(string flags, string elements, string expected) =>
        Assert.AreEqual(expected, Print("sort", Strings(elements.Split(',')), S(flags)));

    [TestMethod]
    public void Sort_LexicallyWithCollections_SortsByTheirJsonText() =>
        Assert.AreEqual(
            Lines("[", "  [1, 2],", "  \"z\",", "  {", "    \"a\": [", "      1,", "      {", "        \"x\": 2", "      }", "    ]", "  },", "  {", "    \"b\": 1", "  }", "]"),
            Print("sort", Array(Map(("b", I(1))), Ints(1, 2), Map(("a", Array(I(1), Map(("x", I(2)))))), S("z")), S("f")));

    [TestMethod]
    public void Sort_SeventyCaseFoldedTies_LeavesTiesInGosUnstableOrder()
    {
        string expected = "[" + string.Join(", ", SeventyLettersCaseFolded.Split(' ').Select(letter => $"\"{letter}\"")) + "]";

        Assert.AreEqual(expected, Print("sort", Strings(SeventyLetters.Split(' ')), S("c")));
        Assert.AreEqual(
            expected,
            PrintWith("sort", Strings(SeventyLetters.Split(' ')), arguments => I(string.CompareOrdinal(arguments[0].OutputText.ToLowerInvariant(), arguments[1].OutputText.ToLowerInvariant()))));
    }

    [TestMethod]
    [DataRow("", "a:3,b:2,c:1")]
    [DataRow("v", "c:1,b:2,a:3")]
    [DataRow("vr", "a:3,b:2,c:1")]
    public void Sort_MapWithFlags_SortsByKeyOrValue(string flags, string expected) =>
        Assert.AreEqual(expected, Entries(Print("sort", Map(("c", I(1)), ("a", I(3)), ("b", I(2))), S(flags))));

    [TestMethod]
    [DataRow("", "9:3,10:1,x:2")]
    [DataRow("f", "10:1,9:3,x:2")]
    public void Sort_MapWithNumericKeys_ComparesParsedKeys(string flags, string expected) =>
        Assert.AreEqual(expected, Entries(Print("sort", Map(("10", I(1)), ("9", I(3)), ("x", I(2))), S(flags))));

    [TestMethod]
    public void Sort_MapKeysNumerically_FallsBackToTextForKeysGoCannotParse() =>
        Assert.AreEqual(
            " 7:6,-0x10:4,5:2,1e1:1,abc:5,inf:3",
            Entries(Print("sort", Map(("1e1", I(1)), ("5", I(2)), ("inf", I(3)), ("-0x10", I(4)), ("abc", I(5)), (" 7", I(6))), S("n"))));

    [TestMethod]
    [DataRow("t", "a:2,B:1,b9:4,b10:3")]
    [DataRow("c", "a:2,B:1,b10:3,b9:4")]
    public void Sort_MapKeysFolded_IgnoresCase(string flags, string expected) =>
        Assert.AreEqual(expected, Entries(Print("sort", Map(("B", I(1)), ("a", I(2)), ("b10", I(3)), ("b9", I(4))), S(flags))));

    [TestMethod]
    [DataRow("vc", "B,a,C", "y:a,x:B,z:C")]
    [DataRow("vt", "b10,b9,B1", "z:B1,y:b9,x:b10")]
    public void Sort_MapValuesFolded_IgnoresCase(string flags, string values, string expected)
    {
        string[] texts = values.Split(',');

        Assert.AreEqual(expected, Entries(Print("sort", Map(("x", S(texts[0])), ("y", S(texts[1])), ("z", S(texts[2]))), S(flags))));
    }

    [TestMethod]
    [DataRow("vf", "z:10,y:a,x:b")]
    [DataRow("vfr", "x:b,y:a,z:10")]
    public void Sort_MapValuesLexically_ComparesText(string flags, string expected) =>
        Assert.AreEqual(expected, Entries(Print("sort", Map(("x", S("b")), ("y", S("a")), ("z", I(10))), S(flags))));

    [TestMethod]
    public void Sort_EmptyCollections_GivesThemBack()
    {
        Assert.AreEqual("[]", Print("sort", Ints()));
        Assert.AreEqual("{}", Print("sort", Map()));
    }

    [TestMethod]
    public void Sort_NonCollection_GivesError()
    {
        Assert.AreEqual("(error)", Print("sort", I(3)));
        Assert.AreEqual("(error)", Print("sort", S("abc")));
        Assert.AreEqual("(error)", Print("sort", MillerValue.Absent));
        Assert.AreEqual("(error)", Print("sort", MillerValue.Empty));
        Assert.AreEqual("(error)", Print("sort", I(3), S("f")));
        Assert.AreEqual("(error)", PrintWith("sort", I(3), _ => I(0)));
    }

    [TestMethod]
    public void Sort_SecondArgumentNeitherStringNorFunction_StopsMiller()
    {
        Assert.AreEqual("mlr: sort: second argument must be a string or function; got int.", FailureOf(() => Print("sort", Ints(3, 1), I(7))));
        Assert.AreEqual("mlr: sort: second argument must be a string or function; got bool.", FailureOf(() => Print("sort", Ints(1), MillerValue.True)));
        Assert.AreEqual("mlr: sort: second argument must be a string or function; got map.", FailureOf(() => Print("sort", Ints(1), Map())));
        Assert.AreEqual("mlr: sort: second argument must be a string or function; got int.", FailureOf(() => Print("sort", I(3), I(4))));
    }

    [TestMethod]
    public void Sort_ArrayWithComparator_SortsByItsAnswer()
    {
        Assert.AreEqual("[5, 3, 2, 1]", PrintWith("sort", Ints(5, 2, 3, 1), arguments => I(arguments[1].IntValue.CompareTo(arguments[0].IntValue))));
        Assert.AreEqual("[1, 2]", PrintWith("sort", Ints(1, 2), _ => F(1.5)));
    }

    [TestMethod]
    public void Sort_MapWithComparator_PassesKeysAndValues() =>
        Assert.AreEqual(
            "c:1,b:2,a:3",
            Entries(PrintWith("sort", Map(("c", I(1)), ("a", I(3)), ("b", I(2))), arguments => I(arguments[1].IntValue.CompareTo(arguments[3].IntValue)))));

    [TestMethod]
    public void Sort_ComparatorReturnsNonNumber_StopsMillerNamingTheComparator() =>
        Assert.AreEqual(
            "mlr: sort: comparator function \"function-literal-000001\" returned non-number \"x\".",
            FailureOf(() => PrintWith("sort", Ints(5, 2, 3, 1), _ => S("x"))));

    [TestMethod]
    [DataRow("", "1|true|\"\"|\"x\"|\"\"|\"61\"|\"6869\"|\"6869\"|[1]|{}")]
    [DataRow("r", "{}|[1]|\"6869\"|\"6869\"|\"61\"|\"\"|\"x\"|\"\"|true|1")]
    [DataRow("f", "\"\"|\"\"|1|\"61\"|\"6869\"|\"6869\"|[1]|true|\"x\"|{}")]
    [DataRow("fr", "{}|\"x\"|true|[1]|\"6869\"|\"6869\"|\"61\"|1|\"\"|\"\"")]
    [DataRow("c", "\"\"|\"\"|1|\"61\"|\"6869\"|\"6869\"|[1]|true|\"x\"|{}")]
    [DataRow("cr", "{}|\"x\"|true|[1]|\"6869\"|\"6869\"|\"61\"|1|\"\"|\"\"")]
    [DataRow("t", "1|\"61\"|\"6869\"|\"x\"|\"\"|true|\"\"|\"6869\"|[1]|{}")]
    [DataRow("tr", "\"x\"|\"6869\"|\"61\"|1|\"\"|true|\"\"|{}|[1]|\"6869\"")]
    public void Sort_ArrayHoldingBytes_SortsBytesAfterStringsOrByTheirHexText(string flags, string expected) =>
        Assert.AreEqual(
            "[\n  " + expected.Replace("|", ",\n  ", StringComparison.Ordinal) + "\n]",
            Print("sort", Array(B("hi"), I(1), B("a"), S("x"), B(""), MillerValue.True, MillerValue.Empty, Ints(1), Map(), B("hi")), S(flags)));

    [TestMethod]
    [DataRow("", "p:6869,q:1,r:61,s:x,t:,u:")]
    [DataRow("v", "q:1,u:,s:x,t:,r:61,p:6869")]
    [DataRow("vr", "p:6869,r:61,t:,s:x,u:,q:1")]
    [DataRow("vf", "t:,u:,q:1,r:61,p:6869,s:x")]
    [DataRow("vfr", "s:x,p:6869,r:61,q:1,t:,u:")]
    [DataRow("vc", "t:,u:,q:1,r:61,p:6869,s:x")]
    [DataRow("vcr", "s:x,p:6869,r:61,q:1,t:,u:")]
    [DataRow("vt", "q:1,r:61,p:6869,s:x,t:,u:")]
    [DataRow("vtr", "s:x,p:6869,r:61,q:1,t:,u:")]
    public void Sort_MapHoldingBytes_SortsByKeyOrValue(string flags, string expected) =>
        Assert.AreEqual(
            expected,
            Entries(Print("sort", Map(("p", B("hi")), ("q", I(1)), ("r", B("a")), ("s", S("x")), ("t", B("")), ("u", MillerValue.Empty)), S(flags))));

    private static string Entries(string printedMap) =>
        string.Join(',', printedMap.Split('\n')[1..^1].Select(line => line.Trim().TrimEnd(',').Replace("\"", string.Empty, StringComparison.Ordinal).Replace(": ", ":", StringComparison.Ordinal)));

    private static MillerValue B(string text) => MillerValue.FromBytes(System.Text.Encoding.UTF8.GetBytes(text));
}
