namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class EncodingFunctionsTests
{
    [TestMethod]
    [DataRow("base64_encode", "s:hello", "string:aGVsbG8=")]
    [DataRow("base64_encode", "empty", "empty")]
    [DataRow("base64_encode", "i:12", "error")]
    [DataRow("base64_encode", "absent", "error")]
    [DataRow("base64_decode", "s:aGVsbG8=", "string:68656c6c6f")]
    [DataRow("base64_decode", "empty", "empty")]
    [DataRow("base64_decode", "s:!!", "error")]
    [DataRow("base64_decode", "i:12", "error")]
    [DataRow("base64_decode", "absent", "error")]
    [DataRow("hex_encode", "s:hé", "string:68c3a9")]
    [DataRow("hex_encode", "i:12", "error")]
    [DataRow("hex_encode", "empty", "empty")]
    [DataRow("hex_decode", "s:6869", "string:6869")]
    [DataRow("hex_decode", "s:zz", "error")]
    [DataRow("hex_decode", "s:686", "error")]
    [DataRow("hex_decode", "absent", "error")]
    [DataRow("latin1_to_utf8", "s:abc", "string:abc")]
    [DataRow("latin1_to_utf8", "s:é", "string:Ã©")]
    [DataRow("latin1_to_utf8", "i:12", "int:12")]
    [DataRow("latin1_to_utf8", "absent", "absent")]
    [DataRow("latin1_to_utf8", "arr1", "array:[int:1]")]
    [DataRow("utf8_to_latin1", "s:abc", "string:abc")]
    [DataRow("utf8_to_latin1", "s:a€", "error")]
    [DataRow("utf8_to_latin1", "i:12", "int:12")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Utf8ToLatin1_LatinOneCharacter_KeepsTheCharacter()
    {
        // mlr writes the byte 0xE9 itself; snip's strings hold characters (ADR-0115).
        string result = StringCalls.CallAndDescribe("utf8_to_latin1", "s:é");

        Assert.AreEqual("string:é", result);
    }
}
