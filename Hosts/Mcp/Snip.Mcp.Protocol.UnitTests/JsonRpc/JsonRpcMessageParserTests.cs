using System.Text;

namespace Snip.Mcp.Protocol.JsonRpc;

[TestClass]
public sealed class JsonRpcMessageParserTests
{
    [TestMethod]
    [DataRow("7")]
    [DataRow("\"seven\"")]
    public void Parse_Request_ReturnsItsIdMethodAndParams(string id)
    {
        JsonRpcMessage message = Parse($$$"""{"jsonrpc":"2.0","id":{{{id}}},"method":"tools/call","params":{"name":"find"}}""");

        Assert.AreEqual(id, message.Id?.GetRawText());
        Assert.AreEqual("tools/call", message.Method);
        Assert.AreEqual("find", message.FindParameter("name")?.GetString());
        Assert.IsNull(message.FindParameter("arguments"));
    }

    [TestMethod]
    [DataRow("""{"jsonrpc":"2.0","method":"a"}""")]
    [DataRow("""{"jsonrpc":"2.0","method":"a","params":null}""")]
    public void Parse_NotificationWithoutParams_ReturnsNullIdAndParams(string line)
    {
        JsonRpcMessage message = Parse(line);

        Assert.IsNull(message.Id);
        Assert.IsNull(message.Params);
        Assert.IsNull(message.FindParameter("name"));
    }

    [TestMethod]
    public void FindParameter_ArrayParams_ReturnsNull()
    {
        JsonRpcMessage message = Parse("""{"jsonrpc":"2.0","method":"a","params":["name"]}""");

        Assert.IsNotNull(message.Params);
        Assert.IsNull(message.FindParameter("name"));
    }

    [TestMethod]
    [DataRow("{")]
    [DataRow("{} {}")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"\ud800"}""", DisplayName = "Half a surrogate pair")]
    public void Parse_NotJson_ThrowsParseErrorWithoutId(string line) => AssertParseError(Encoding.UTF8.GetBytes(line));

    [TestMethod]
    public void Parse_NotUtf8_ThrowsParseErrorWithoutId() => AssertParseError([(byte)'"', 0xFF, (byte)'"']);

    [TestMethod]
    [DataRow("[]", null, "the message is not a JSON object.")]
    [DataRow("""{"jsonrpc":"2.0","id":null,"method":"a"}""", null, "id is not a string or a number.")]
    [DataRow("""{"jsonrpc":"2.0","id":{},"method":"a"}""", null, "id is not a string or a number.")]
    [DataRow("""{"id":1,"method":"a"}""", "1", "jsonrpc is not \"2.0\".")]
    [DataRow("""{"jsonrpc":2.0,"id":1,"method":"a"}""", "1", "jsonrpc is not \"2.0\".")]
    [DataRow("""{"jsonrpc":"1.0","id":1,"method":"a"}""", "1", "jsonrpc is not \"2.0\".")]
    [DataRow("""{"jsonrpc":"2.0","id":1}""", "1", "method is not a string.")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":5}""", "1", "method is not a string.")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"a","params":"b"}""", "1", "params is not an object or an array.")]
    public void Parse_NotARequest_ThrowsInvalidRequestWithTheIdItCouldRead(string line, string? id, string reason)
    {
        JsonRpcException exception = Assert.ThrowsExactly<JsonRpcException>(() => Parse(line));

        Assert.AreEqual(JsonRpcErrorCodes.InvalidRequest, exception.Code);
        Assert.AreEqual($"Invalid Request: {reason}", exception.Message);
        Assert.AreEqual(id, exception.Id?.GetRawText());
    }

    private static void AssertParseError(byte[] line)
    {
        JsonRpcException exception = Assert.ThrowsExactly<JsonRpcException>(() => JsonRpcMessageParser.Parse(line));

        Assert.AreEqual(JsonRpcErrorCodes.ParseError, exception.Code);
        Assert.AreEqual("Parse error", exception.Message);
        Assert.IsNull(exception.Id);
    }

    private static JsonRpcMessage Parse(string line) => JsonRpcMessageParser.Parse(Encoding.UTF8.GetBytes(line));
}
