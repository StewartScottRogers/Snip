namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class LengthFunctionsTests
{
    [TestMethod]
    [DataRow("strlen", "s:abc", "int:3")]
    [DataRow("strlen", "s:héllo", "int:5")]
    [DataRow("strlen", "empty", "int:0")]
    [DataRow("strlen", "absent", "error")]
    [DataRow("strlen", "i:123", "error")]
    [DataRow("strlen", "f:1.5", "error")]
    [DataRow("strlen", "true", "error")]
    [DataRow("strlen", "map", "error")]
    [DataRow("strlen", "error", "error")]
    [DataRow("strlen", "b:héllo", "int:6")]
    [DataRow("truncate", "s:héllo|i:2", "string:hé")]
    [DataRow("truncate", "s:ab|i:5", "string:ab")]
    [DataRow("truncate", "s:ab|i:-1", "error")]
    [DataRow("truncate", "s:ab|s:x", "error")]
    [DataRow("truncate", "s:ab|f:1.5", "error")]
    [DataRow("truncate", "i:12345|i:2", "error")]
    [DataRow("truncate", "absent|i:2", "absent")]
    [DataRow("truncate", "s:ab|absent", "absent")]
    [DataRow("truncate", "error|i:2", "error")]
    [DataRow("truncate", "s:ab|error", "error")]
    [DataRow("truncate", "empty|i:0", "empty")]
    [DataRow("leftpad", "i:5|i:10|s:0", "string:0000000005")]
    [DataRow("leftpad", "s:ab|i:5|s:xy", "string:xyab")]
    [DataRow("leftpad", "s:ab|i:1|s:x", "string:ab")]
    [DataRow("leftpad", "s:ab|s:5|s:x", "error")]
    [DataRow("leftpad", "absent|i:5|s:x", "absent")]
    [DataRow("leftpad", "s:a|absent|s:x", "absent")]
    [DataRow("leftpad", "s:a|i:5|absent", "absent")]
    [DataRow("leftpad", "s:é|i:3|s:à", "string:ààé")]
    [DataRow("leftpad", "map|i:5|s:x", "string:xxx{}")]
    [DataRow("leftpad", "arr|i:4|s:x", "string:xx[]")]
    [DataRow("leftpad", "f:1.5|i:5|i:0", "string:001.5")]
    [DataRow("leftpad", "map1|i:14|s:x", "string:xx{\n  \"a\": 1\n}")]
    [DataRow("leftpad", "map1|s:a|s:x", "error")]
    [DataRow("leftpad", "s:a|i:8|arr1", "string:[1][1]a")]
    [DataRow("rightpad", "i:5|i:10|s:0", "string:5000000000")]
    [DataRow("rightpad", "s:ab|i:5|s:xy", "string:abxy")]
    [DataRow("rightpad", "s:é|i:3|s:ab", "string:éab")]
    [DataRow("rightpad", "s:a|f:5.0|s:x", "error")]
    [DataRow("rightpad", "arr1|i:5|s:x", "string:[1]xx")]
    [DataRow("rightpad", "error|i:5|s:x", "error")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("leftpad")]
    [DataRow("rightpad")]
    public void Pad_EmptyPadString_GivesInputUnchanged(string name)
    {
        // mlr 6.24.0 never returns from leftpad("a", 5, ""); snip pads with nothing (ADR-0115).
        string result = StringCalls.CallAndDescribe(name, "s:a|i:5|empty");

        Assert.AreEqual("string:a", result);
    }
}
