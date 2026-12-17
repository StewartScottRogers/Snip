namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class WhitespaceFunctionsTests
{
    [TestMethod]
    [DataRow("lstrip", "s:  \t a b  ", "string:a b  ")]
    [DataRow("lstrip", "absent", "absent")]
    [DataRow("rstrip", "s:  a b \t ", "string:  a b")]
    [DataRow("strip", "s:  a b  ", "string:a b")]
    [DataRow("strip", "i:12", "int:12")]
    [DataRow("strip", "s:  ", "empty")]
    [DataRow("collapse_whitespace", "s: a   b\t\tc  ", "string: a b c ")]
    [DataRow("collapse_whitespace", "s:a\n\nb", "string:a b")]
    [DataRow("collapse_whitespace", "i:12", "int:12")]
    [DataRow("clean_whitespace", "s:  a   b  ", "string:a b")]
    [DataRow("clean_whitespace", "s: a\n\n b ", "string:a b")]
    [DataRow("clean_whitespace", "s:  12  ", "int:12")]
    [DataRow("clean_whitespace", "i:12", "int:12")]
    [DataRow("clean_whitespace", "absent", "string:(absent)")]
    [DataRow("clean_whitespace", "empty", "empty")]
    [DataRow("clean_whitespace", "map", "string:{}")]
    [DataRow("clean_whitespace", "map1", "error")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }
}
