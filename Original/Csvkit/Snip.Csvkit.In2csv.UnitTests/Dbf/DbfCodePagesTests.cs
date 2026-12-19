using Snip.Csvkit.In2csv.Dbf;

namespace Snip.Csvkit.In2csv.UnitTests.Dbf;

/// <summary>dbfread 2.0.7's <c>guess_encoding</c> (<c>dbfread/codepages.py</c>).</summary>
[TestClass]
public sealed class DbfCodePagesTests
{
    [TestMethod]
    [DataRow(0x03, "cp1252")]
    [DataRow(0x96, "cp10007", DisplayName = "mac_cyrillic")]
    [DataRow(0x05, "ascii", DisplayName = "Unknown: dbfread falls back to ascii")]
    public void Guess_LanguageDriver_IsItsCodec(int languageDriver, string expected)
    {
        Assert.AreEqual(expected, DbfCodePages.Guess(languageDriver));
    }
}
