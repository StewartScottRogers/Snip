namespace Snip.Jq.Builtins.Strings.UnitTests.Oniguruma;

/// <summary>Each regex modifier letter, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqRegexModifiersTests
{
    [TestMethod]
    [DataRow("g", "[match(\"a\";\"g\")] | length", "\"aa\"", "2")]
    [DataRow("i", "test(\"B\";\"i\")", "\"abc\"", "true")]
    [DataRow("x", "[test(\"a b\";\"x\"), test(\"a#c\\nb\";\"x\"), test(\"a[ ]b\";\"x\")]", "\"ab\"", "[true,true,false]")]
    [DataRow("no letter", "[test(\"a$\"), test(\"^b\"), test(\"a.b\")]", "\"a\\nb\"", "[false,false,false]")]
    [DataRow("s", "[test(\"a$\";\"s\"), test(\"^b\";\"s\"), test(\"a.b\";\"s\")]", "\"a\\nb\"", "[false,false,false]")]
    [DataRow("m", "[test(\"a$\";\"m\"), test(\"^b\";\"m\"), test(\"a.b\";\"m\")]", "\"a\\nb\"", "[false,false,true]")]
    [DataRow("p", "[test(\"a$\";\"p\"), test(\"^b\";\"p\"), test(\"a.b\";\"p\")]", "\"a\\nb\"", "[false,false,true]")]
    [DataRow("$ before a final newline", "[test(\"a$\"), test(\"a\\\\Z\"), test(\"a\\\\z\"), test(\"a$\";\"s\")]", "\"a\\n\"", "[true,true,false,true]")]
    [DataRow("l", "[match(\"ab|abc\";\"l\")], [match(\"ab|abc\";\"gl\")], [match(\"a|ab\";\"l\")]", "\"ab abc\"", "[{\"offset\":3,\"length\":3,\"string\":\"abc\",\"captures\":[]}]\n[{\"offset\":3,\"length\":3,\"string\":\"abc\",\"captures\":[]}]\n[{\"offset\":0,\"length\":2,\"string\":\"ab\",\"captures\":[]}]")]
    [DataRow("l from a later position", "[match(\"a|ab|x\";\"l\")] | map(.string)", "\"xab\"", "[\"ab\"]")]
    [DataRow("n", "[match(\"x*\";\"n\")], [match(\"x*\";\"gn\")], [match(\"b*\";\"n\")], [match(\"a?\";\"gn\")]", "\"abc\"", "[]\n[]\n[{\"offset\":1,\"length\":1,\"string\":\"b\",\"captures\":[]}]\n[{\"offset\":0,\"length\":1,\"string\":\"a\",\"captures\":[]}]")]
    [DataRow("g l n", "[match(\"ab|b\";\"gln\")] | map(.offset)", "\"abab\"", "[0,2]")]
    [DataRow("l ending on a surrogate pair", "[match(\"a😀?|x\";\"l\")] | map(.string)", "\"a😀\"", "[\"a😀\"]")]
    [DataRow("l before a surrogate pair", "[match(\"a😀|x\";\"l\")] | map(.string)", "\"a😀😀\"", "[\"a😀\"]")]
    [DataRow("g l empty", "[match(\"\";\"gl\")] | map(.offset)", "\"ab\"", "[0,1,2]")]
    [DataRow("g with i", "[match(\"foo\";\"gi\")] | map(.string)", "\"foo bar FOO\"", "[\"foo\",\"FOO\"]")]
    public void Parse_ModifierLetter_MatchesJq(string letter, string program, string input, string expected)
    {
        Assert.AreEqual(expected, StringsProgramRunner.Run(program, input), letter);
    }
}
