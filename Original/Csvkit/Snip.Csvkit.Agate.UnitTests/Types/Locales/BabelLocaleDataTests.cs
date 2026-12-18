using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Locales;

namespace Snip.Csvkit.Agate.UnitTests.Types.Locales;

/// <summary>Pins Babel 2.19.0's <c>babel/localedata.py</c> (<c>exists</c>, <c>normalize_locale</c>, <c>load</c>) over CLDR 49.</summary>
[TestClass]
public sealed class BabelLocaleDataTests
{
    private static readonly BabelLocaleDataDirectory Linux = new(IsWindows: false, IgnoresCase: false);
    private static readonly BabelLocaleDataDirectory MacOs = new(IsWindows: false, IgnoresCase: true);
    private static readonly BabelLocaleDataDirectory Windows = new(IsWindows: true, IgnoresCase: true);

    /// <summary><c>exists</c>: a data file, or a name <c>normalize_locale</c> finds with case ignored.</summary>
    [TestMethod]
    public void Exists_Names_AsBabelFindsThem()
    {
        Assert.IsTrue(BabelLocaleData.Exists("de_DE", Linux));
        Assert.IsTrue(BabelLocaleData.Exists("root", Linux));
        Assert.IsTrue(BabelLocaleData.Exists("DE_de", Linux));
        Assert.IsTrue(BabelLocaleData.Exists("x/DE", MacOs));
        Assert.IsTrue(BabelLocaleData.Exists("C:x\\de", Windows));
        Assert.IsFalse(BabelLocaleData.Exists("x/DE", Linux));
        Assert.IsFalse(BabelLocaleData.Exists("x\\de", Linux));
        Assert.IsFalse(BabelLocaleData.Exists("ROOT", Linux));
        Assert.IsFalse(BabelLocaleData.Exists(string.Empty, Linux));
        Assert.ThrowsExactly<ArgumentNullException>(() => BabelLocaleData.Exists("de", null!));
    }

    /// <summary><c>resolve_locale_filename</c> refuses Windows' reserved names, case ignored, by stem (lines 55-56).</summary>
    /// <param name="name">The name.</param>
    /// <param name="fileName">The basename named in the message.</param>
    [TestMethod]
    [DataRow("con", "con")]
    [DataRow("x/LPT1", "LPT1")]
    [DataRow("x/com9.txt", "com9.txt")]
    public void Exists_ReservedNameOnWindows_RaisesValueError(string name, string fileName)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => BabelLocaleData.Exists(name, Windows));

        Assert.AreEqual($"Name {fileName} is invalid on Windows", error.Message);
        Assert.IsFalse(BabelLocaleData.Exists(name, Linux));
    }

    /// <summary><c>_windows_reserved_name_re</c>: case ignored, and <c>$</c> matching before a final newline.</summary>
    [TestMethod]
    public void IsWindowsReservedName_Stems_MatchAsPythonRegex()
    {
        Assert.IsTrue(BabelLocaleData.IsWindowsReservedName("NUL"));
        Assert.IsTrue(BabelLocaleData.IsWindowsReservedName("aux\n"));
        Assert.IsTrue(BabelLocaleData.IsWindowsReservedName("Lpt0"));
        Assert.IsFalse(BabelLocaleData.IsWindowsReservedName("com10"));
        Assert.IsFalse(BabelLocaleData.IsWindowsReservedName("con\n\n"));
    }

    /// <summary><c>normalize_locale</c> strips and lowers, and leaves <c>root</c> out (<c>locale_identifiers</c>).</summary>
    [TestMethod]
    public void NormalizeLocale_Names_MatchIdentifiers()
    {
        Assert.AreEqual("de_DE", BabelLocaleData.NormalizeLocale(" DE_de "));
        Assert.IsNull(BabelLocaleData.NormalizeLocale("root"));
        Assert.IsNull(BabelLocaleData.NormalizeLocale("xx"));
    }

    /// <summary><c>_is_non_likely_script</c>: <c>lang_Script</c> alone, with a script other than the likely one.</summary>
    [TestMethod]
    public void IsNonLikelyScript_Names_FollowLikelySubtags()
    {
        Assert.IsTrue(BabelLocaleData.IsNonLikelyScript("sr_Latn"));
        Assert.IsFalse(BabelLocaleData.IsNonLikelyScript("sr_Cyrl"));
        Assert.IsFalse(BabelLocaleData.IsNonLikelyScript("sr_Latn_RS"));
        Assert.IsFalse(BabelLocaleData.IsNonLikelyScript("de"));
        Assert.IsFalse(BabelLocaleData.IsNonLikelyScript("1x"));
    }

    /// <summary><c>parse_locale(None)</c> fails when the language has no likely subtags.</summary>
    [TestMethod]
    public void IsNonLikelyScript_LanguageWithoutLikelySubtags_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => BabelLocaleData.IsNonLikelyScript("qqq_Latn"));

        Assert.AreEqual("empty locale identifier", error.Message);
    }

    /// <summary>Every locale data file Babel 2.19.0 ships loads and gives both symbols.</summary>
    [TestMethod]
    public void LoadNumberSymbols_EveryLocaleFile_GivesBothSymbols()
    {
        foreach (string name in BabelLocaleDataTestNames())
        {
            BabelNumberSymbols symbols = BabelLocaleData.LoadNumberSymbols(name, Linux);

            Assert.IsFalse(string.IsNullOrEmpty(symbols.Group), name);
            Assert.IsFalse(string.IsNullOrEmpty(symbols.Decimal), name);
        }
    }

    /// <summary>A missing parent fails <c>load</c> as <c>open</c> does, before the locale's own file.</summary>
    [TestMethod]
    public void LoadNumberSymbols_MissingParent_RaisesFileNotFoundError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => BabelLocaleData.LoadNumberSymbols("qq_DE", Linux));

        Assert.AreEqual("FileNotFoundError", error.TypeName);
        Assert.AreEqual("[Errno 2] No such file or directory: 'babel/locale-data/qq.dat'", error.Message);
        Assert.ThrowsExactly<ArgumentNullException>(() => BabelLocaleData.LoadNumberSymbols("de", null!));
    }

    /// <summary><c>os.path.basename</c> and <c>os.path.splitext</c> as <c>posixpath</c> and <c>ntpath</c> give them.</summary>
    [TestMethod]
    public void BasenameAndStemOf_Paths_SplitAsPython()
    {
        Assert.AreEqual("de", BabelLocaleData.Basename("a/b/de", isWindows: false));
        Assert.AreEqual("b\\de", BabelLocaleData.Basename("a/b\\de", isWindows: false));
        Assert.AreEqual("de", BabelLocaleData.Basename("a/b\\de", isWindows: true));
        Assert.AreEqual("de", BabelLocaleData.Basename("C:de", isWindows: true));
        Assert.AreEqual("d", BabelLocaleData.Basename("d", isWindows: true));
        Assert.AreEqual("con", BabelLocaleData.StemOf("con.txt"));
        Assert.AreEqual(".con", BabelLocaleData.StemOf(".con"));
        Assert.AreEqual("..x", BabelLocaleData.StemOf("..x"));
        Assert.AreEqual("con", BabelLocaleData.StemOf("con"));
    }

    private static IEnumerable<string> BabelLocaleDataTestNames() => BabelCldrTables.LocaleFiles.Keys;
}
