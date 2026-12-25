using System.Text;
using System.Text.RegularExpressions;

namespace Snip.UnixPaths;

[TestClass]
public sealed class PathBytesTests
{
    // An attribute cannot hold half a surrogate pair, so the expected text writes one as an escape.
    [TestMethod]
    [DataRow("", "")]
    [DataRow("676F6F64", "good")]
    [DataRow("626164FF", "bad\\uDCFF")]
    [DataRow("C3A980", "é\\uDC80")]
    [DataRow("E282", "\\uDCE2\\uDC82", DisplayName = "a character cut short")]
    [DataRow("C0AF", "\\uDCC0\\uDCAF", DisplayName = "an overlong slash is no slash")]
    [DataRow("EDB280", "\\uDCED\\uDCB2\\uDC80", DisplayName = "a surrogate written as UTF-8")]
    [DataRow("F09F9880FF", "\U0001F600\\uDCFF")]
    [DataRow("EFBFBD", "\uFFFD")]
    [DataRow("0A1B5B33316D0D", "\n\u001B[31m\r")]
    public void TextOf_Bytes_GivesTextThatStandsForThemAlone(string bytes, string expected)
    {
        string text = PathBytes.TextOf(Convert.FromHexString(bytes));

        Assert.AreEqual(Regex.Unescape(expected), text);
        Assert.AreEqual(bytes, Convert.ToHexString(PathBytes.Of(text)));
        Assert.AreEqual(bytes + "00", Convert.ToHexString(PathBytes.NullTerminated(text)));
    }

    [TestMethod]
    public void TextOf_EveryPairOfBytes_NeverGivesOneTextForTwoNames()
    {
        HashSet<string> texts = [];
        for (int pair = 0; pair < 0x10000; pair++)
        {
            byte[] bytes = [(byte)(pair >> 8), (byte)pair];
            string text = PathBytes.TextOf(bytes);

            Assert.IsTrue(texts.Add(text), Convert.ToHexString(bytes));
            CollectionAssert.AreEqual(bytes, PathBytes.Of(text));
        }
    }

    [TestMethod]
    public void TextOf_ValidUtf8_IsWhatDotNetReads()
    {
        const string Name = "naïve ～ \U0001F600 \u0085\u202E";

        Assert.AreEqual(Name, PathBytes.TextOf(Encoding.UTF8.GetBytes(Name)));
        Assert.IsFalse(PathBytes.HasByteOutsideUtf8(Name));
    }

    [TestMethod]
    public void Of_HalfASurrogatePairThatStandsForNoByte_IsTheReplacementCharacter()
    {
        Assert.AreEqual("61EFBFBD", Convert.ToHexString(PathBytes.Of("a\uD800")));
        Assert.AreEqual("EFBFBDFF", Convert.ToHexString(PathBytes.Of("\uDC7F\uDCFF")));
        Assert.AreEqual("EFBFBD", Convert.ToHexString(PathBytes.Of("\uDD00")));
        Assert.IsFalse(PathBytes.HasByteOutsideUtf8("a\uD800\uDC7F\uDD00"));
        Assert.IsTrue(PathBytes.HasByteOutsideUtf8("a\uDC80"));
    }

    [TestMethod]
    public void ReplacementTextOf_Text_ShowsOneReplacementCharacterForACharacterCutShort()
    {
        const string Text = "caf\u00E9 \U0001F600 \uFFFD";

        Assert.AreSame(Text, PathBytes.ReplacementTextOf(Text));
        Assert.AreEqual("cut\uFFFDx", PathBytes.ReplacementTextOf("cut\uDCE2\uDC82x"));
        Assert.AreEqual("\uFFFD\uFFFD", PathBytes.ReplacementTextOf("\uDCC0\uDCAF"));
    }

    [TestMethod]
    public void Compare_Texts_OrdersThemByTheirBytes()
    {
        string[] expected = ["", "a", "ab", "x\uDC80", "xé", "x\uFF5E", "x\uFFFD", "x\U0001F600", "x\U0001F601", "x\uDCFE", "x\uDCFF"];

        CollectionAssert.AreEqual(expected, expected.Reverse().Order(Comparer<string>.Create(PathBytes.Compare)).ToArray());
        Assert.AreEqual(0, PathBytes.Compare("x\uDCFF", "x\uDCFF"));
    }

    [TestMethod]
    public void EachMember_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => PathBytes.Of(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => PathBytes.HasByteOutsideUtf8(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => PathBytes.Compare(null!, ""));
        Assert.ThrowsExactly<ArgumentNullException>(() => PathBytes.Compare("", null!));
    }
}
