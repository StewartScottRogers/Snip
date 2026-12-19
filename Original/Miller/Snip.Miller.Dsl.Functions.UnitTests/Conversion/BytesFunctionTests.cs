using System.Text;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Miller's <c>bytes</c>, and <c>string</c> and JSON text of a bytes value. Every expected value was
/// measured with mlr 6.24.0: <c>mlr -n put 'end{print ...; print typeof(...)}'</c>.
/// </summary>
[TestClass]
public sealed class BytesFunctionTests
{
    [TestMethod]
    [DataRow("s:hi", "bytes 6869")]
    [DataRow("s:abc", "bytes 616263")]
    [DataRow("s:1", "bytes 31")]
    [DataRow("s:0x10", "bytes 30783130")]
    [DataRow("s: ", "bytes 20")]
    [DataRow("s:é", "bytes c3a9")]
    [DataRow("empty", "bytes ")]
    [DataRow("absent", "absent ")]
    [DataRow("3", "error (error)")]
    [DataRow("1.5", "error (error)")]
    [DataRow("true", "error (error)")]
    [DataRow("map", "error (error)")]
    [DataRow("error", "error (error)")]
    [DataRow("d:1", "error (error)")]
    [DataRow("d:abc", "bytes 616263")]
    [DataRow("d:", "bytes ")]
    public void Evaluate_Bytes_GivesMillersValue(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("bytes", arguments));
    }

    [TestMethod]
    public void Call_BytesOfArray_GivesError()
    {
        Assert.AreEqual("error (error)", ConversionCalls.Call("bytes", ConversionCalls.Array(MillerValue.FromInt(1))));
    }

    [TestMethod]
    public void Call_BytesOfBytes_GivesTheSameBytes()
    {
        Assert.AreEqual("bytes 61", ConversionCalls.Call("bytes", Bytes("a")));
    }

    [TestMethod]
    [DataRow("hi", "string hi")]
    [DataRow("a\tb", "string a\tb")]
    [DataRow("é", "string é")]
    [DataRow("", "empty ")]
    public void Call_StringOfBytes_GivesTheBytesAsText(string text, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Call("string", Bytes(text)));
    }

    [TestMethod]
    public void Call_StringOfMapHoldingBytes_WritesTheHexQuoted()
    {
        MillerValue map = ConversionCalls.Map(("a", Bytes("hi")), ("b", Bytes(string.Empty)));

        Assert.AreEqual("string {\n  \"a\": \"6869\",\n  \"b\": \"\"\n}", ConversionCalls.Call("string", map));
    }

    [TestMethod]
    public void Call_StringOfArrayHoldingBytes_WritesTheHexQuoted()
    {
        Assert.AreEqual("string [\"6869\"]", ConversionCalls.Call("string", ConversionCalls.Array(Bytes("hi"))));
    }

    [TestMethod]
    public void Describe_MapHoldingBytes_PrintsAsMillersJson()
    {
        Assert.AreEqual("map {\n  \"a\": \"610962\"\n}", ConversionCalls.Describe(ConversionCalls.Map(("a", Bytes("a\tb")))));
    }

    private static MillerValue Bytes(string text) => MillerValue.FromBytes(Encoding.UTF8.GetBytes(text));
}
