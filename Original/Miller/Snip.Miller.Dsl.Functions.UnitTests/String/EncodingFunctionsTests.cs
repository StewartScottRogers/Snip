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
    [DataRow("base64_encode", "b:hi", "string:aGk=")]
    [DataRow("base64_encode", "b:", "empty")]
    [DataRow("base64_decode", "s:aGVsbG8=", "bytes:68656c6c6f")]
    [DataRow("base64_decode", "s:/w==", "bytes:ff")]
    [DataRow("base64_decode", "empty", "bytes:")]
    [DataRow("base64_decode", "s:!!", "error")]
    [DataRow("base64_decode", "i:12", "error")]
    [DataRow("base64_decode", "absent", "error")]
    [DataRow("hex_encode", "s:hé", "string:68c3a9")]
    [DataRow("hex_encode", "i:12", "error")]
    [DataRow("hex_encode", "empty", "empty")]
    [DataRow("hex_encode", "b:hi", "string:6869")]
    [DataRow("hex_encode", "b:", "empty")]
    [DataRow("hex_decode", "s:6869", "bytes:6869")]
    [DataRow("hex_decode", "empty", "bytes:")]
    [DataRow("hex_decode", "s:6", "error")]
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
    [DataRow("utf8_to_latin1", "b:hi", "bytes:6869")]
    [DataRow("utf8_to_latin1", "b:", "bytes:")]
    [DataRow("latin1_to_utf8", "b:hi", "bytes:6869")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("base64_encode", "ff00", "string:/wA=")]
    [DataRow("hex_encode", "ff00", "string:ff00")]
    [DataRow("latin1_to_utf8", "e9", "bytes:e9")]
    [DataRow("utf8_to_latin1", "c3a9", "bytes:c3a9")]
    public void Call_BytesThatAreNotUtf8_GivesMeasuredValue(string name, string hex, string expected)
    {
        MillerValue bytes = StringCalls.Call("hex_decode", MillerValue.FromString(hex));

        string result = StringCalls.Describe(StringCalls.Call(name, bytes));

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Latin1Functions_TextWithBytes_GiveTheBytesOfMlr()
    {
        Assert.AreEqual("string:caf\udce9", StringCalls.CallAndDescribe("utf8_to_latin1", "s:café"));
        Assert.AreEqual("string:é", StringCalls.Describe(StringCalls.Call("latin1_to_utf8", MillerValue.FromString("\udce9"))));
        Assert.AreEqual("string:ff61", StringCalls.Describe(StringCalls.Call("hex_encode", MillerValue.FromString("\udcffa"))));
    }
}
