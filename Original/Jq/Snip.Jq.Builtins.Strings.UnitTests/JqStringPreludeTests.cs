namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary>
/// builtin.jq's string definitions (in Snip.Jq.Evaluator's prelude), bound once the string builtins are registered.
/// Answers measured from the pinned jq-1.8.2.
/// </summary>
[TestClass]
public sealed class JqStringPreludeTests
{
    [TestMethod]
    [DataRow("join(\",\")", "[\"a\",1,null,true,false,\"b\"]", "\"a,1,,true,false,b\"")]
    [DataRow("join(\",\")", "[]", "\"\"")]
    [DataRow("join(\"-\")", "[null]", "\"\"")]
    [DataRow("join(null)", "[1,2]", "\"12\"")]
    [DataRow("join(\",\")", "{\"a\":\"x\",\"b\":\"y\"}", "\"x,y\"")]
    [DataRow("join(\",\")", "[[1]]", ": string (\"\") and array ([1]) cannot be added")]
    [DataRow("join(\",\")", "\"ab\"", ": Cannot iterate over string (\"ab\")")]
    [DataRow("join(1)", "[\"a\",\"b\"]", ": string (\"a\") and number (1) cannot be added")]
    public void Join_Input_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("ltrimstr(\"foo\"), rtrimstr(\"bar\"), ltrimstr(\"x\"), trimstr(\"f\")", "\"foobar\"", "\"bar\"\n\"foo\"\n\"foobar\"\n\"oobar\"")]
    [DataRow("trimstr(\"a\")", "\"aba\"", "\"b\"")]
    [DataRow("ltrimstr(\"a\")", "1", ": startswith() requires string inputs")]
    [DataRow("ltrimstr(1)", "\"a\"", ": startswith() requires string inputs")]
    [DataRow("rtrimstr(\"a\")", "1", ": endswith() requires string inputs")]
    [DataRow("trimstr(1)", "\"a\"", ": startswith() requires string inputs")]
    public void TrimStr_Input_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("ascii_downcase, ascii_upcase", "\"aBc ÀÉ\"", "\"abc ÀÉ\"\n\"ABC ÀÉ\"")]
    [DataRow("ascii_downcase", "1", ": explode input must be a string")]
    [DataRow("ascii_upcase", "[65]", ": explode input must be a string")]
    public void AsciiCase_Input_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("test(\"B\";\"i\"), test(\"B\"), test(\"b\";null), test([\"B\",\"i\"]), test([\"b\"])", "\"abc\"", "true\nfalse\ntrue\ntrue\ntrue")]
    [DataRow("test([])", "\"abc\"", ": array not a string or array")]
    [DataRow("test(1)", "\"abc\"", ": number not a string or array")]
    [DataRow("test({})", "\"abc\"", ": object not a string or array")]
    [DataRow("test(\"a\")", "1", ": number (1) cannot be matched, as it is not a string")]
    public void Test_Input_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("[match(\"foo\")]", "\"foo bar foo\"", "[{\"offset\":0,\"length\":3,\"string\":\"foo\",\"captures\":[]}]")]
    [DataRow("[match(\"foo\";\"g\")]", "\"foo bar foo\"", "[{\"offset\":0,\"length\":3,\"string\":\"foo\",\"captures\":[]},{\"offset\":8,\"length\":3,\"string\":\"foo\",\"captures\":[]}]")]
    [DataRow("match([\"b\",\"g\"])", "\"abc\"", "{\"offset\":1,\"length\":1,\"string\":\"b\",\"captures\":[]}")]
    [DataRow("[match([\"b\"])]|length", "\"abc\"", "1")]
    [DataRow("match([])", "\"abc\"", ": array not a string or array")]
    [DataRow("[match(\"x\")]", "\"foo\"", "[]")]
    public void Match_Input_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("capture(\"(?<a>[a-z]+)-(?<n>[0-9]+)\")", "\"xyzzy-14\"", "{\"a\":\"xyzzy\",\"n\":\"14\"}")]
    [DataRow("[capture(\"(?<l>[a-z])(?<d>[0-9])\";\"g\")]", "\"a1b2\"", "[{\"l\":\"a\",\"d\":\"1\"},{\"l\":\"b\",\"d\":\"2\"}]")]
    [DataRow("capture(\"(?<x>a)(?<x>b)\")", "\"ab\"", "{\"x\":\"b\"}")]
    [DataRow("capture(\"(?<x>a)|(?<x>b)\")", "\"a\"", "{\"x\":null}")]
    [DataRow("capture(\"(?<x>a)|(?<x>b)\")", "\"b\"", "{\"x\":\"b\"}")]
    [DataRow("capture([\"(?<x>B)\",\"i\"]), capture([\"(?<x>b)\"])", "\"b\"", "{\"x\":\"b\"}\n{\"x\":\"b\"}")]
    [DataRow("capture(1)", "\"b\"", ": number not a string or array")]
    public void Capture_Input_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("[scan(\"c\")], [scan(\"(a)(b)\")], [scan(\"B\";\"i\")]", "\"abcabc\"", "[\"c\",\"c\"]\n[[\"a\",\"b\"],[\"a\",\"b\"]]\n[\"b\",\"b\"]")]
    [DataRow("[scan([\"B\",\"i\"])]", "\"ab\"", ": array ([\"B\",\"i\"]) is not a string")]
    [DataRow("[scan(\"b\";\"g\")]", "\"ab\"", "[\"b\"]")]
    public void Scan_Input_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("[splits(\", *\")]", "\"ab,cd, ef\"", "[\"ab\",\"cd\",\"ef\"]")]
    [DataRow("split(\", *\"; null)", "\"ab,cd, ef\"", "[\"ab\",\"cd\",\"ef\"]")]
    [DataRow("[splits(\"x\";\"i\")]", "\"aXbxc\"", "[\"a\",\"b\",\"c\"]")]
    [DataRow("[splits(\"\")]", "\"abc\"", "[\"\",\"a\",\"b\",\"c\",\"\"]")]
    [DataRow("[splits(\"a\")]", "1", ": number (1) cannot be matched, as it is not a string")]
    [DataRow("split(\"a\";\"q\")", "\"a\"", ": qg is not a valid modifier string")]
    public void Splits_Input_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("sub(\"b\";\"X\"), gsub(\"b\";\"X\"), sub(\"B\";\"X\";\"i\"), gsub(\"B\";\"X\";\"i\"), gsub(\"\";\"-\"), gsub(\"^\";\">\")", "\"abcabc\"", "\"aXcabc\"\n\"aXcaXc\"\n\"aXcabc\"\n\"aXcaXc\"\n\"-a-b-c-a-b-c-\"\n\">abcabc\"")]
    [DataRow("sub(\"(?<l>[a-z])\";\"<\\(.l)>\")", "\"Abc\"", "\"A<b>c\"")]
    [DataRow("[sub(\"(?<x>b)\";\"1\\(.x)\",\"2\")]", "\"abc\"", "[\"a1bc\",\"a2c\"]")]
    [DataRow("[gsub(\"(?<x>b)\";\"1\",\"2\")]", "\"abab\"", "[\"a1a1\",\"a2a2\"]")]
    [DataRow("gsub(\"a*\";\"-\")", "\"aaa\"", "\"--\"")]
    [DataRow("gsub(\"(?<x>.)\";\"\\(.x|ascii_upcase)\")", "\"abc\"", "\"ABC\"")]
    [DataRow("[sub(\"b\";empty)]", "\"abc\"", "[\"abc\"]")]
    [DataRow("gsub(\"\";\"-\")", "\"é\"", "\"-é--\"")]
    [DataRow("sub(\"b\";1)", "\"abc\"", ": string (\"a\") and number (1) cannot be added")]
    [DataRow("sub(1;\"x\")", "\"abc\"", ": number (1) is not a string")]
    [DataRow("sub(\"a\";\"b\")", "1", ": number (1) cannot be matched, as it is not a string")]
    [DataRow("gsub(\"b\";\"x\";\"q\")", "\"abc\"", ": qg is not a valid modifier string")]
    public void Sub_Input_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }
}
