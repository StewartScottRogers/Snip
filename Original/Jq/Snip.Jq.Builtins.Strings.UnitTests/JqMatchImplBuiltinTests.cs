namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary>
/// <c>_match_impl</c> through <c>match</c> and <c>test</c>: the match objects, offsets in code points and the
/// argument errors, measured from the pinned jq-1.8.2.
/// </summary>
[TestClass]
public sealed class JqMatchImplBuiltinTests
{
    [TestMethod]
    [DataRow("[match(\"😀(b)\")]", "\"aé😀b\"", "[{\"offset\":2,\"length\":2,\"string\":\"😀b\",\"captures\":[{\"offset\":3,\"length\":1,\"string\":\"b\",\"name\":null}]}]")]
    [DataRow("[match(\"(?<x>a)(b)(?<y>z)?\";\"g\")]", "\"abc\"", "[{\"offset\":0,\"length\":2,\"string\":\"ab\",\"captures\":[{\"offset\":0,\"length\":1,\"string\":\"a\",\"name\":\"x\"},{\"offset\":1,\"length\":1,\"string\":\"b\",\"name\":null},{\"offset\":-1,\"string\":null,\"length\":0,\"name\":\"y\"}]}]")]
    [DataRow("[match(\"(a)|(b)\";\"g\")]", "\"abc\"", "[{\"offset\":0,\"length\":1,\"string\":\"a\",\"captures\":[{\"offset\":0,\"length\":1,\"string\":\"a\",\"name\":null},{\"offset\":-1,\"string\":null,\"length\":0,\"name\":null}]},{\"offset\":1,\"length\":1,\"string\":\"b\",\"captures\":[{\"offset\":-1,\"string\":null,\"length\":0,\"name\":null},{\"offset\":1,\"length\":1,\"string\":\"b\",\"name\":null}]}]")]
    [DataRow("[match(\"(?=u)\";\"g\")]", "\"qux\"", "[{\"offset\":1,\"length\":0,\"string\":\"\",\"captures\":[]}]")]
    [DataRow("[match(\"(?<e>)y\")]", "\"xyz\"", "[{\"offset\":1,\"length\":1,\"string\":\"y\",\"captures\":[{\"offset\":1,\"string\":\"\",\"length\":0,\"name\":\"e\"}]}]")]
    [DataRow("[match(\"a*\";\"g\")]", "\"aa\"", "[{\"offset\":0,\"length\":2,\"string\":\"aa\",\"captures\":[]},{\"offset\":2,\"length\":0,\"string\":\"\",\"captures\":[]}]")]
    [DataRow("[match(\"(a)|(?<n>)\";\"g\")] | map(.captures)", "\"ab\"", "[[{\"offset\":0,\"length\":1,\"string\":\"a\",\"name\":null},{\"offset\":-1,\"string\":null,\"length\":0,\"name\":\"n\"}],[{\"offset\":-1,\"string\":null,\"length\":0,\"name\":null},{\"offset\":1,\"string\":\"\",\"length\":0,\"name\":\"n\"}],[{\"offset\":-1,\"string\":null,\"length\":0,\"name\":null},{\"offset\":2,\"string\":\"\",\"length\":0,\"name\":\"n\"}]]")]
    [DataRow("[match(\"(?<=(a))b|(a)\";\"g\")] | map(.captures | map(.offset))", "\"ab\"", "[[-1,0],[0,-1]]")]
    public void Invoke_Match_GivesJqsMatchObjects(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("[match(\"\";\"g\")] | map(.offset)", "\"aé😀b\"", "[0,1,2,2,3,3,3,3,4]")]
    [DataRow("[match(\"x?\";\"g\")] | map(.offset)", "\"é\"", "[0,1,1]")]
    [DataRow("[match(\"a?\";\"g\")] | map([.offset,.length])", "\"éa\"", "[[0,0],[1,0],[1,1],[2,0]]")]
    [DataRow("[match(\"(?=é)|$\";\"g\")] | map(.offset)", "\"é\"", "[0,1]")]
    [DataRow("[match(\"\\\\b\";\"g\")] | map(.offset)", "\"éa\"", "[0,1,2]")]
    [DataRow("[match(\".\";\"g\")] | map(.string)", "\"😀a\"", "[\"😀\",\"a\"]")]
    public void Invoke_EmptyMatchesInsideCharacters_MatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("test(\"a\";1)", ": number (1) is not a string")]
    [DataRow("test(\"a\";\"q\")", ": q is not a valid modifier string")]
    [DataRow("test(\"a\";\"gq\")", ": gq is not a valid modifier string")]
    [DataRow("test(\"a\";\"g😀\")", ": g😀 is not a valid modifier string")]
    [DataRow("_match_impl(1; null; false)", ": number (1) is not a string")]
    [DataRow("_match_impl(\"a\"; null; 1)", "[{\"offset\":0,\"length\":1,\"string\":\"a\",\"captures\":[]}]")]
    public void Invoke_BadArguments_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, "\"a\""));
    }
}
