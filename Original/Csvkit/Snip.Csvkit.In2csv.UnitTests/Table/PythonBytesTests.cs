using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Table;

/// <summary>CPython 3.14's <c>bytes.__repr__</c> (<c>Objects/bytesobject.c</c>, <c>PyBytes_Repr</c>).</summary>
[TestClass]
public sealed class PythonBytesTests
{
    [TestMethod]
    [DataRow(new byte[] { 0x41, 0x42 }, "b'AB'", DisplayName = "Printable bytes")]
    [DataRow(new byte[] { 0x41, 0x27 }, "b\"A'\"", DisplayName = "A single quote and no double quote: double quotes")]
    [DataRow(new byte[] { 0x27, 0x22 }, "b'\\'\"'", DisplayName = "Both quotes: single quotes, the single escaped")]
    [DataRow(new byte[] { 0x5C, 0x09, 0x0A, 0x0D, 0x00, 0x7F, 0xFF }, "b'\\\\\\t\\n\\r\\x00\\x7f\\xff'", DisplayName = "Escapes")]
    public void Repr_Bytes_IsPythonsRepr(byte[] bytes, string expected)
    {
        Assert.AreEqual(expected, PythonBytes.Repr(bytes));
    }
}
