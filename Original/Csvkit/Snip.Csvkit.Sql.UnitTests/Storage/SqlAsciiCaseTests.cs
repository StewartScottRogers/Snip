using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Storage;

/// <summary>
/// ASCII-only case folding: <c>datatype3.html</c> section 7, NOCASE folds "the 26 upper case characters of ASCII" and
/// "only ASCII characters are case folded".
/// </summary>
[TestClass]
public sealed class SqlAsciiCaseTests
{
    [TestMethod]
    public void ToUpper_MixedText_FoldsOnlyAsciiLetters()
    {
        string upper = SqlAsciiCase.ToUpper("abz_\u00e9AZ");

        Assert.AreEqual("ABZ_\u00e9AZ", upper);
    }

    [TestMethod]
    public void ToLower_MixedText_FoldsOnlyAsciiLetters()
    {
        string lower = SqlAsciiCase.ToLower("ABZ@[\u00c9az");

        Assert.AreEqual("abz@[\u00c9az", lower);
    }

    [TestMethod]
    [DataRow((byte)'A', (byte)'a')]
    [DataRow((byte)'Z', (byte)'z')]
    [DataRow((byte)'@', (byte)'@', DisplayName = "The byte before A is not a letter")]
    [DataRow((byte)'[', (byte)'[', DisplayName = "The byte after Z is not a letter")]
    [DataRow((byte)0xC3, (byte)0xC3, DisplayName = "A UTF-8 lead byte is left alone")]
    public void ToLower_AByte_FoldsOnlyAsciiUpperCase(byte value, byte expected)
    {
        byte lower = SqlAsciiCase.ToLower(value);

        Assert.AreEqual(expected, lower);
    }

    [TestMethod]
    public void ToUpper_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlAsciiCase.ToUpper(null!));
    }
}
