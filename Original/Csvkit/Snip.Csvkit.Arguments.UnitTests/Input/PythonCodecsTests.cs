using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Arguments.UnitTests.Input;

/// <summary>Python codec lookup and strict decoding as CPython 3.14's <c>open(path, encoding=...)</c> does.</summary>
[TestClass]
public sealed class PythonCodecsTests
{
    [TestMethod]
    [DataRow("utf-8-sig", new byte[] { 0xEF, 0xBB, 0xBF, 0x61 }, "a")]
    [DataRow("UTF8_SIG", new byte[] { 0x61 }, "a")]
    [DataRow("utf-8", new byte[] { 0xEF, 0xBB, 0xBF, 0x61 }, "\uFEFFa")]
    [DataRow("utf8", new byte[] { 0xC3, 0xA9 }, "\u00e9")]
    [DataRow("latin-1", new byte[] { 0xE9 }, "\u00e9")]
    [DataRow("Latin_1", new byte[] { 0xE9 }, "\u00e9")]
    [DataRow("cp1252", new byte[] { 0x80 }, "\u20ac")]
    [DataRow("windows-1252", new byte[] { 0x80 }, "\u20ac")]
    [DataRow("ascii", new byte[] { 0x61 }, "a")]
    [DataRow("utf-16", new byte[] { 0xFF, 0xFE, 0x61, 0x00 }, "a")]
    [DataRow("utf-16", new byte[] { 0xFE, 0xFF, 0x00, 0x61 }, "a")]
    [DataRow("utf-16", new byte[] { 0x61, 0x00 }, "a")]
    [DataRow("utf-16-le", new byte[] { 0x61, 0x00 }, "a")]
    [DataRow("utf-16-be", new byte[] { 0x00, 0x61 }, "a")]
    [DataRow("utf-32", new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x61, 0x00, 0x00, 0x00 }, "a")]
    [DataRow("utf-32", new byte[] { 0x00, 0x00, 0xFE, 0xFF, 0x00, 0x00, 0x00, 0x61 }, "a")]
    [DataRow("utf-32", new byte[] { 0x61, 0x00, 0x00, 0x00 }, "a")]
    [DataRow("utf-32-le", new byte[] { 0x61, 0x00, 0x00, 0x00 }, "a")]
    [DataRow("utf-32-be", new byte[] { 0x00, 0x00, 0x00, 0x61 }, "a")]
    public void Decode_KnownCodec_DecodesAsPython(string encoding, byte[] bytes, string expected)
    {
        Assert.AreEqual(expected, PythonCodecs.Decode(bytes, encoding));
    }

    [TestMethod]
    [DataRow("no-such-codec")]
    [DataRow("cp99999")]
    [DataRow("utf-8:strict")]
    public void Decode_UnknownCodec_IsLookupError(string encoding)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonCodecs.Decode([], encoding));

        Assert.AreEqual("LookupError", error.TypeName);
        Assert.AreEqual($"unknown encoding: {encoding}", error.Message);
    }

    [TestMethod]
    [DataRow("utf-8-sig")]
    [DataRow("ascii")]
    [DataRow("utf-16-le")]
    public void Decode_InvalidBytes_RaisesDecoderFallbackException(string encoding)
    {
        Assert.ThrowsExactly<DecoderFallbackException>(() => PythonCodecs.Decode([0xFF, 0xD8, 0x80], encoding));
    }

    [TestMethod]
    public void Normalize_Name_LowersAndReadsEachPunctuationRunAsOneHyphen()
    {
        Assert.AreEqual("utf-8-sig", PythonCodecs.Normalize(" UTF 8_:SIG: "));
        Assert.AreEqual("iso8859.1", PythonCodecs.Normalize("ISO8859.1"));
    }
}
