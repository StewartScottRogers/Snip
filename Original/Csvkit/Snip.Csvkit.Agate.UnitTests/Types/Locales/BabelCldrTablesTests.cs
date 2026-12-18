using Snip.Csvkit.Agate.Types.Locales;

namespace Snip.Csvkit.Agate.UnitTests.Types.Locales;

/// <summary>Pins the CLDR 49 tables Babel 2.19.0's <c>import_cldr.py</c> writes into <c>global.dat</c>.</summary>
[TestClass]
public sealed class BabelCldrTablesTests
{
    /// <summary>A later key, on the same line or a later one, replaces an earlier one, as a Python dict assignment does.</summary>
    [TestMethod]
    public void ReadPairs_RepeatedKey_KeepsLast()
    {
        IReadOnlyDictionary<string, string> pairs = BabelCldrTables.ReadPairs(["a>b c>d  a>x", "a>e"]);

        Assert.HasCount(2, pairs);
        Assert.AreEqual("e", pairs["a"]);
        Assert.AreEqual("d", pairs["c"]);
    }

    /// <summary>
    /// Entries cited from CLDR 49: <c>likelySubtags.xml</c> (<c>zh_TW</c>, <c>en</c>), <c>supplementalMetadata.xml</c>
    /// (<c>iw</c>, <c>polytoni</c>), <c>supplementalData.xml</c>'s <c>parentLocales</c> (<c>en_AU</c>), and 1,148 locale files.
    /// </summary>
    [TestMethod]
    public void Tables_CldrEntries_AreRead()
    {
        Assert.AreEqual("zh_Hant_TW", BabelCldrTables.LikelySubtags["zh_TW"]);
        Assert.AreEqual("en_Latn_US", BabelCldrTables.LikelySubtags["en"]);
        Assert.AreEqual("he", BabelCldrTables.LanguageAliases["iw"]);
        Assert.AreEqual("polyton", BabelCldrTables.VariantAliases["polytoni"]);
        Assert.AreEqual("Zinh", BabelCldrTables.ScriptAliases["Qaai"]);
        Assert.AreEqual("DE", BabelCldrTables.TerritoryAliases["DD"]);
        Assert.AreEqual("en_001", BabelCldrTables.ParentExceptions["en_AU"]);
        Assert.HasCount(1148, BabelCldrTables.LocaleFiles);
        Assert.AreEqual("de", BabelCldrTables.LocaleFileNamesIgnoringCase["DE"]);
    }
}
