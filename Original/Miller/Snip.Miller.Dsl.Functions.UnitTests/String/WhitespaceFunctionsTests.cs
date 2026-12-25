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
    [DataRow("clean_whitespace", "map1", "string:{\n  \"a\": 1\n}")]
    [DataRow("clean_whitespace", "arr1", "string:[1]")]
    [DataRow("clean_whitespace", "true", "bool:true")]
    [DataRow("clean_whitespace", "s: false ", "bool:false")]
    [DataRow("clean_whitespace", "s: 010 ", "string:010")]
    [DataRow("strip", "s: true ", "string:true")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void CleanWhitespace_TextWithAByte_KeepsTheByte() =>
        Assert.AreEqual("string:a\udcff b", StringCalls.Describe(StringCalls.Call("clean_whitespace", MillerValue.FromString(" a\udcff  b "))));

    /// <summary>The whitespace inside a map or an array stays as it is, and so does a byte that is not UTF-8.</summary>
    [TestMethod]
    public void CleanWhitespace_MapAndArray_GiveTheirJsonTextUnchanged()
    {
        MillerMap plain = new();
        plain.Put("c", MillerValue.FromString("a  b"));
        MillerMap map = new();
        map.Put("c  d", MillerValue.FromString("a  b\udcff"));

        Assert.AreEqual("string:{\n  \"c\": \"a  b\"\n}", StringCalls.Describe(StringCalls.Call("clean_whitespace", MillerValue.FromMap(plain))));
        Assert.AreEqual("string:{\n  \"c  d\": \"a  b\udcff\"\n}", StringCalls.Describe(StringCalls.Call("clean_whitespace", MillerValue.FromMap(map))));
        Assert.AreEqual("string:[\"a  b\"]", StringCalls.Describe(StringCalls.Call("clean_whitespace", MillerValue.FromArray([MillerValue.FromString("a  b")]))));
    }
}
