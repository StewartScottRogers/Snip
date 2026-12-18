using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Locales;

namespace Snip.Csvkit.Agate.UnitTests.Types.Locales;

/// <summary>Pins Babel 2.19.0's <c>Locale.parse</c> (<c>babel/core.py</c>, lines 294-458) over CLDR 49.</summary>
[TestClass]
public sealed class BabelLocaleTests
{
    private static readonly BabelLocaleDataDirectory Linux = new(IsWindows: false, IgnoresCase: false);
    private static readonly BabelLocaleDataDirectory Windows = new(IsWindows: true, IgnoresCase: true);

    /// <summary>The identifier the parse returns (<c>str(locale)</c>) and the data file it reads.</summary>
    /// <param name="identifier">The identifier parsed.</param>
    /// <param name="expected"><c>str()</c> of the locale.</param>
    /// <param name="dataIdentifier">The data file read.</param>
    [TestMethod]
    [DataRow("de_DE", "de_DE", "de_DE", DisplayName = "Found as given (line 401)")]
    [DataRow("de_DE.UTF-8@euro", "de_DE@euro", "de_DE", DisplayName = "Modifier kept, data without it (lines 224-229)")]
    [DataRow("ZH_hANT_tw", "zh_Hant_TW", "zh_Hant_TW", DisplayName = "Casing normalized (docstring)")]
    [DataRow("zh_TW", "zh_Hant_TW", "zh_Hant_TW", DisplayName = "likely_subtags['zh_TW'] (lines 431-436)")]
    [DataRow("und_AT", "de_AT", "de_AT", DisplayName = "likely_subtags['und_AT'] = de_Latn_AT, reduced (docstring)")]
    [DataRow("iw_IL", "he_IL", "he_IL", DisplayName = "language_aliases['iw'] = he, then likely_subtags['he'] reduced (lines 440-454)")]
    [DataRow("C", "en_US_POSIX", "en_US_POSIX", DisplayName = "C reads as en_US_POSIX (lines 381-383)")]
    [DataRow("posix.UTF-8", "en_US_POSIX", "en_US_POSIX", DisplayName = "POSIX with an encoding")]
    [DataRow("en_ZZ", "en_US", "en_US", DisplayName = "Territory ZZ dropped, likely_subtags['en'] = en_Latn_US reduced (lines 425, 431-436)")]
    [DataRow("de_DD", "de_DE", "de_DE", DisplayName = "territory_aliases['DD'] = DE, then likely_subtags['de'] reduced")]
    [DataRow("de_Zzzz_DE", "de_DE", "de_DE", DisplayName = "Script Zzzz dropped (line 427)")]
    [DataRow("de_Qaai_DE", "de_DE", "de_DE", DisplayName = "script_aliases['Qaai'] = Zinh, then likely_subtags['de'] reduced")]
    [DataRow("root", "root", "root", DisplayName = "root.dat exists")]
    [DataRow("de@x/fr", "de@x/fr", "de@x/fr", DisplayName = "exists and load take the basename (localedata.py, line 54)")]
    public void Parse_Identifier_FindsLocale(string identifier, string expected, string dataIdentifier)
    {
        BabelLocale locale = BabelLocale.Parse(identifier, Linux);

        Assert.AreEqual(expected, locale.ToString());
        Assert.AreEqual(dataIdentifier, locale.DataIdentifier);
    }

    /// <summary><c>de@x/fr</c> exists as <c>fr.dat</c> and reads French symbols, as Babel's basename makes it.</summary>
    [TestMethod]
    public void GetNumberSymbols_PathInModifier_ReadsBasenameData()
    {
        BabelLocale locale = BabelLocale.Parse("de@x/fr", Linux);

        BabelNumberSymbols symbols = locale.GetNumberSymbols();

        Assert.AreEqual(new BabelNumberSymbols("\u202F", ","), symbols);
        Assert.AreEqual(new BabelLocaleParts("de", null, null, null, "x/fr"), locale.Parts);
    }

    /// <summary>The overload without a directory uses the running platform's.</summary>
    [TestMethod]
    public void Parse_WithoutDirectory_UsesCurrentPlatform()
    {
        BabelLocale locale = BabelLocale.Parse("de_DE");

        Assert.AreEqual(new BabelNumberSymbols(".", ","), locale.GetNumberSymbols());
    }

    /// <summary>Unknown locales raise <c>UnknownLocaleError</c> naming the parsed identifier (line 456).</summary>
    /// <param name="identifier">The identifier parsed.</param>
    /// <param name="message">The message.</param>
    [TestMethod]
    [DataRow("en_XX", "unknown locale 'en_XX'", DisplayName = "Likely subtags of en do not help")]
    [DataRow("qqq", "unknown locale 'qqq'", DisplayName = "No likely subtags at all")]
    [DataRow("con", "unknown locale 'con'", DisplayName = "con is only reserved on Windows")]
    public void Parse_UnknownLocale_RaisesUnknownLocaleError(string identifier, string message)
    {
        BabelUnknownLocaleException error = Assert.ThrowsExactly<BabelUnknownLocaleException>(() => BabelLocale.Parse(identifier, Linux));

        Assert.AreEqual(message, error.Message);
    }

    /// <summary><c>Locale.parse('')</c> raises the <c>ValueError</c> of lines 366-375.</summary>
    [TestMethod]
    public void Parse_Empty_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => BabelLocale.Parse(string.Empty, Linux));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(
            "Empty locale identifier value: ''\n\nIf you didn't explicitly pass an empty value to a Babel function, this could be caused by there being no suitable locale environment variables for the API you tried to use.",
            error.Message);
    }

    /// <summary>On Windows <c>resolve_locale_filename</c> refuses a reserved name (localedata.py, lines 55-56).</summary>
    [TestMethod]
    public void Parse_ReservedNameOnWindows_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => BabelLocale.Parse("con", Windows));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("Name con is invalid on Windows", error.Message);
    }

    /// <summary>A case-insensitive file system finds <c>DE.dat</c> through a variant path; Linux's does not.</summary>
    [TestMethod]
    public void Parse_CaseDifferentBasename_DependsOnFileSystem()
    {
        BabelLocale locale = BabelLocale.Parse("x_abcde/de", Windows);

        Assert.AreEqual("x_ABCDE/DE", locale.DataIdentifier);
        Assert.AreEqual(new BabelNumberSymbols(".", ","), locale.GetNumberSymbols());
        Assert.ThrowsExactly<BabelUnknownLocaleException>(() => BabelLocale.Parse("x_abcde/de", Linux));
    }

    /// <summary>
    /// <c>normalize_locale</c> matches <c>ca_ES_VALENCIA </c> stripped, but no data file has the space, so
    /// <c>load</c>'s <c>open</c> fails.
    /// </summary>
    [TestMethod]
    public void GetNumberSymbols_FoundOnlyByNormalizing_RaisesFileNotFoundError()
    {
        BabelLocale locale = BabelLocale.Parse("ca_ES_valencia ", Linux);

        PythonException error = Assert.ThrowsExactly<PythonException>(locale.GetNumberSymbols);

        Assert.AreEqual("FileNotFoundError", error.TypeName);
        Assert.AreEqual("[Errno 2] No such file or directory: 'babel/locale-data/ca_ES_VALENCIA .dat'", error.Message);
    }

    /// <summary>Null arguments are refused.</summary>
    [TestMethod]
    public void Parse_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => BabelLocale.Parse(null!, Linux));
        Assert.ThrowsExactly<ArgumentNullException>(() => BabelLocale.Parse("de", null!));
    }
}
