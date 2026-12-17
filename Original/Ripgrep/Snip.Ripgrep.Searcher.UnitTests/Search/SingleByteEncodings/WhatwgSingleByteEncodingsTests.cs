using System.Text;

namespace Snip.Ripgrep.Searcher.Search.SingleByteEncodings;

[TestClass]
public sealed class WhatwgSingleByteEncodingsTests
{
    // Bytes 0x80-0xFF as rg 16.0.0 decodes them (measured: one byte per line, rg -E <name> -N '' file), which is WHATWG's index-<name>.txt.
    private const string C1Controls =
        "\u0080\u0081\u0082\u0083\u0084\u0085\u0086\u0087\u0088\u0089\u008A\u008B\u008C\u008D\u008E\u008F" +
        "\u0090\u0091\u0092\u0093\u0094\u0095\u0096\u0097\u0098\u0099\u009A\u009B\u009C\u009D\u009E\u009F";

    private const string Iso885910 = C1Controls +
        "\u00A0\u0104\u0112\u0122\u012A\u0128\u0136\u00A7\u013B\u0110\u0160\u0166\u017D\u00AD\u016A\u014A" +
        "\u00B0\u0105\u0113\u0123\u012B\u0129\u0137\u00B7\u013C\u0111\u0161\u0167\u017E\u2015\u016B\u014B" +
        "\u0100\u00C1\u00C2\u00C3\u00C4\u00C5\u00C6\u012E\u010C\u00C9\u0118\u00CB\u0116\u00CD\u00CE\u00CF" +
        "\u00D0\u0145\u014C\u00D3\u00D4\u00D5\u00D6\u0168\u00D8\u0172\u00DA\u00DB\u00DC\u00DD\u00DE\u00DF" +
        "\u0101\u00E1\u00E2\u00E3\u00E4\u00E5\u00E6\u012F\u010D\u00E9\u0119\u00EB\u0117\u00ED\u00EE\u00EF" +
        "\u00F0\u0146\u014D\u00F3\u00F4\u00F5\u00F6\u0169\u00F8\u0173\u00FA\u00FB\u00FC\u00FD\u00FE\u0138";

    private const string Iso885914 = C1Controls +
        "\u00A0\u1E02\u1E03\u00A3\u010A\u010B\u1E0A\u00A7\u1E80\u00A9\u1E82\u1E0B\u1EF2\u00AD\u00AE\u0178" +
        "\u1E1E\u1E1F\u0120\u0121\u1E40\u1E41\u00B6\u1E56\u1E81\u1E57\u1E83\u1E60\u1EF3\u1E84\u1E85\u1E61" +
        "\u00C0\u00C1\u00C2\u00C3\u00C4\u00C5\u00C6\u00C7\u00C8\u00C9\u00CA\u00CB\u00CC\u00CD\u00CE\u00CF" +
        "\u0174\u00D1\u00D2\u00D3\u00D4\u00D5\u00D6\u1E6A\u00D8\u00D9\u00DA\u00DB\u00DC\u00DD\u0176\u00DF" +
        "\u00E0\u00E1\u00E2\u00E3\u00E4\u00E5\u00E6\u00E7\u00E8\u00E9\u00EA\u00EB\u00EC\u00ED\u00EE\u00EF" +
        "\u0175\u00F1\u00F2\u00F3\u00F4\u00F5\u00F6\u1E6B\u00F8\u00F9\u00FA\u00FB\u00FC\u00FD\u0177\u00FF";

    private const string Iso885916 = C1Controls +
        "\u00A0\u0104\u0105\u0141\u20AC\u201E\u0160\u00A7\u0161\u00A9\u0218\u00AB\u0179\u00AD\u017A\u017B" +
        "\u00B0\u00B1\u010C\u0142\u017D\u201D\u00B6\u00B7\u017E\u010D\u0219\u00BB\u0152\u0153\u0178\u017C" +
        "\u00C0\u00C1\u00C2\u0102\u00C4\u0106\u00C6\u00C7\u00C8\u00C9\u00CA\u00CB\u00CC\u00CD\u00CE\u00CF" +
        "\u0110\u0143\u00D2\u00D3\u00D4\u0150\u00D6\u015A\u0170\u00D9\u00DA\u00DB\u00DC\u0118\u021A\u00DF" +
        "\u00E0\u00E1\u00E2\u0103\u00E4\u0107\u00E6\u00E7\u00E8\u00E9\u00EA\u00EB\u00EC\u00ED\u00EE\u00EF" +
        "\u0111\u0144\u00F2\u00F3\u00F4\u0151\u00F6\u015B\u0171\u00F9\u00FA\u00FB\u00FC\u0119\u021B\u00FF";

    [TestMethod]
    [DataRow("csisolatin6", "ISO-8859-10")]
    [DataRow("iso-8859-10", "ISO-8859-10")]
    [DataRow("iso-ir-157", "ISO-8859-10")]
    [DataRow("iso8859-10", "ISO-8859-10")]
    [DataRow("iso885910", "ISO-8859-10")]
    [DataRow("l6", "ISO-8859-10")]
    [DataRow("latin6", "ISO-8859-10")]
    [DataRow("iso-8859-14", "ISO-8859-14")]
    [DataRow("iso8859-14", "ISO-8859-14")]
    [DataRow("iso885914", "ISO-8859-14")]
    [DataRow("iso-8859-16", "ISO-8859-16")]
    [DataRow(" X-User-Defined\t", "x-user-defined")]
    public void FromLabel_HandBuiltLabel_ResolvesToTheHandBuiltEncoding(string label, string expected)
    {
        SearchEncoding encoding = SearchEncoding.FromLabel(label);

        Assert.AreEqual(expected, encoding.Name);
        Assert.AreEqual(expected, encoding.Encoding?.WebName);
    }

    [TestMethod]
    [DataRow("iso-8859-10", Iso885910)]
    [DataRow("iso-8859-14", Iso885914)]
    [DataRow("iso-8859-16", Iso885916)]
    public void Decode_HighHalf_GivesTheWhatwgIndexCodePoints(string label, string expected)
    {
        Assert.AreEqual(expected, DecodeHighHalf(label));
    }

    [TestMethod]
    public void Decode_XUserDefinedHighHalf_GivesF780ToF7FF()
    {
        string expected = string.Concat(Enumerable.Range(0xF780, 0x80).Select(code => (char)code));

        Assert.AreEqual(expected, DecodeHighHalf("x-user-defined"));
    }

    [TestMethod]
    [DataRow("iso-8859-10")]
    [DataRow("iso-8859-14")]
    [DataRow("iso-8859-16")]
    [DataRow("x-user-defined")]
    public void Decode_Ascii_IsAscii(string label)
    {
        byte[] ascii = [.. Enumerable.Range(0, 0x80).Select(code => (byte)code)];

        Assert.AreEqual(Encoding.ASCII.GetString(ascii), EncodingOf(label).GetString(ascii));
    }

    [TestMethod]
    [DataRow("iso-8859-10")]
    [DataRow("iso-8859-14")]
    [DataRow("iso-8859-16")]
    [DataRow("x-user-defined")]
    public void Encode_EveryDecodedCharacter_GivesItsByteBack(string label)
    {
        Encoding encoding = EncodingOf(label);
        byte[] every = [.. Enumerable.Range(0, 0x100).Select(code => (byte)code)];

        CollectionAssert.AreEqual(every, encoding.GetBytes(encoding.GetString(every)));
    }

    [TestMethod]
    public void Encode_CharacterTheIndexLacks_GivesQuestionMark()
    {
        CollectionAssert.AreEqual("a?"u8.ToArray(), EncodingOf("iso-8859-16").GetBytes("a\u00E5"));
    }

    [TestMethod]
    public void MaxCounts_AreOneToOne()
    {
        Encoding encoding = EncodingOf("latin6");

        Assert.AreEqual(7, encoding.GetMaxByteCount(7));
        Assert.AreEqual(7, encoding.GetMaxCharCount(7));
    }

    [TestMethod]
    public void Find_NameDotNetDecodes_ReturnsNull()
    {
        Assert.IsNull(WhatwgSingleByteEncodings.Find("ISO-8859-15"));
    }

    private static Encoding EncodingOf(string label) => SearchEncoding.FromLabel(label).Encoding!;

    private static string DecodeHighHalf(string label) =>
        EncodingOf(label).GetString([.. Enumerable.Range(0x80, 0x80).Select(code => (byte)code)]);
}
