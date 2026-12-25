namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class CaseFunctionsTests
{
    [TestMethod]
    [DataRow("toupper", "s:aBé", "string:ABÉ")]
    [DataRow("toupper", "s:ß", "string:ß")]
    [DataRow("toupper", "i:12", "int:12")]
    [DataRow("toupper", "empty", "empty")]
    [DataRow("toupper", "absent", "absent")]
    [DataRow("toupper", "error", "error")]
    [DataRow("toupper", "true", "bool:true")]
    [DataRow("toupper", "map1", "map:{a=int:1}")]
    [DataRow("tolower", "s:AbÉ", "string:abé")]
    [DataRow("tolower", "d:1E5", "float:1E5")]
    [DataRow("capitalize", "s:éab", "string:Éab")]
    [DataRow("capitalize", "s:abc", "string:Abc")]
    [DataRow("capitalize", "empty", "empty")]
    [DataRow("capitalize", "i:12", "int:12")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Capitalize_FirstCharacterOutsideBasicPlane_UppercasesWholeCodePoint()
    {
        string result = StringCalls.CallAndDescribe("capitalize", "s:\U00010428x");

        Assert.AreEqual("string:\U00010400x", result);
    }

    [TestMethod]
    [DataRow("toupper", "A\uFFFDB")]
    [DataRow("tolower", "a\uFFFDb")]
    [DataRow("capitalize", "A\uFFFDb")]
    public void Call_ByteThatIsNotUtf8_GivesTheReplacementCharacterAsMlrDoes(string name, string expected) =>
        Assert.AreEqual(expected, StringCalls.Call(name, MillerValue.FromString("a\udcffb")).OutputText);
}
