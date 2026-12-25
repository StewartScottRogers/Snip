namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class FormatFunctionsTests
{
    [TestMethod]
    [DataRow("format", "s:{}:{}|i:3|s:x", "string:3:x")]
    [DataRow("format", "s:{}:{}|i:3", "string:3:")]
    [DataRow("format", "s:{}{}|s:a", "string:a")]
    [DataRow("format", "s:{2}:{1}|i:3|s:x", "string:x:3")]
    [DataRow("format", "s:{0}|i:3", "error")]
    [DataRow("format", "s:{99999999999999999999}|i:1", "error")]
    [DataRow("format", "", "empty")]
    [DataRow("format", "i:12|i:3", "error")]
    [DataRow("format", "s:{}|absent", "string:(absent)")]
    [DataRow("format", "s:{}|arr1", "string:[1]")]
    [DataRow("format", "s:{2}{1}|arr1|map1", "string:{\n  \"a\": 1\n}[1]")]
    [DataRow("unformat", "s:{};{}|s:true;false", "array:[bool:true,bool:false]")]
    [DataRow("unformatx", "s:{}|s:true", "array:[string:true]")]
    [DataRow("format", "s:a{x}b|i:1", "string:a{x}b")]
    [DataRow("format", "empty|i:1", "empty")]
    [DataRow("unformat", "s:<>;<>|s:<>;<>", "array:[]")]
    [DataRow("unformat", "s:{}:{}|s:3:4.5", "array:[int:3,float:4.5]")]
    [DataRow("unformat", "s:{}h{}m{}s|s:5h6m7s", "array:[int:5,int:6,int:7]")]
    [DataRow("unformat", "s:{}:|s:3:", "array:[int:3]")]
    [DataRow("unformat", "s:{}:{}|s:3-4", "error")]
    [DataRow("unformat", "s:<{}>|s:<x", "error")]
    [DataRow("unformat", "s:x{}|s:y3", "error")]
    [DataRow("unformat", "i:12|s:3", "error")]
    [DataRow("unformat", "s:{}|i:12", "error")]
    [DataRow("unformat", "s:{}|empty", "array:[empty]")]
    [DataRow("unformat", "s:{}|absent", "error")]
    [DataRow("unformatx", "s:{}:{}|s:3:4.5", "array:[string:3,string:4.5]")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }
}
