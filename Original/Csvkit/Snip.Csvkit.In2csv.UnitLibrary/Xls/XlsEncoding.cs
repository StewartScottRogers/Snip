using System.Globalization;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// The codec of a workbook's byte strings: xlrd 2.0.2's <c>derive_encoding</c> (<c>book.py</c> lines 792-835), from
/// <c>--encoding-xls</c> (<c>encoding_override</c>), else the <c>CODEPAGE</c> record, else <c>iso-8859-1</c>.
/// </summary>
/// <param name="isUnicode">Whether the workbook is BIFF8, whose strings say themselves how they are encoded.</param>
/// <param name="encodingOverride">The <c>--encoding-xls</c> value, or <see langword="null"/>.</param>
/// <param name="log">Where xlrd's warnings go: standard output.</param>
internal sealed class XlsEncoding(bool isUnicode, string? encodingOverride, TextWriter log)
{
    private const int Utf16CodePage = 1200;

    private static readonly Dictionary<int, string> CodePages = new()
    {
        [Utf16CodePage] = XlsText.Utf16,
        [10000] = "mac_roman",
        [10006] = "mac_greek",
        [10007] = "mac_cyrillic",
        [10029] = "mac_latin2",
        [10079] = "mac_iceland",
        [10081] = "mac_turkish",
        [32768] = "mac_roman",
        [32769] = "cp1252",
    };

    private int? codePage;
    private string? name;

    /// <summary>Gets the codec of a workbook before BIFF8, derived when it is not known yet (<c>bk.encoding or bk.derive_encoding()</c>).</summary>
    public string Name => name ?? Derive()!;

    /// <summary>The <c>CODEPAGE</c> record: its code page, and the codec derived anew.</summary>
    /// <param name="value">The code page.</param>
    public void SetCodePage(int value)
    {
        codePage = value;
        Derive();
    }

    /// <summary>
    /// <c>derive_encoding</c>, which xlrd calls again for each record that may need the codec, and which then warns
    /// again when there is no <c>CODEPAGE</c> record.
    /// </summary>
    /// <returns>The codec's name, or <see langword="null"/> the first time for a BIFF8 workbook without one.</returns>
    /// <exception cref="PythonException"><c>LookupError</c> for a codec Python does not know.</exception>
    public string? Derive()
    {
        if (!string.IsNullOrEmpty(encodingOverride))
        {
            name = encodingOverride;
        }
        else if (codePage is int page)
        {
            name = NameOf(page);
        }
        else if (isUnicode)
        {
            codePage = Utf16CodePage;
        }
        else
        {
            log.Write("*** No CODEPAGE record, no encoding_override: will use 'iso-8859-1'\n");
            name = "iso-8859-1";
        }

        if (codePage != Utf16CodePage)
        {
            CheckCodec(name!);
        }

        return name;
    }

    /// <summary>A code page's codec; BIFF8 takes UTF-16 for one it does not know.</summary>
    private string NameOf(int page)
    {
        if (CodePages.TryGetValue(page, out string? known))
        {
            return known;
        }

        if (page is >= 300 and <= 1999)
        {
            return string.Create(CultureInfo.InvariantCulture, $"cp{page}");
        }

        if (isUnicode)
        {
            codePage = Utf16CodePage;
            return XlsText.Utf16;
        }

        return string.Create(CultureInfo.InvariantCulture, $"unknown_codepage_{page}");
    }

    /// <summary>Lines 817-826: a codec that cannot decode ASCII is reported before its error is raised.</summary>
    private void CheckCodec(string codec)
    {
        try
        {
            XlsText.Decode("trial"u8, codec);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException)
        {
            string type = error is PythonException python ? python.TypeName : "UnicodeDecodeError";
            string page = codePage?.ToString(CultureInfo.InvariantCulture) ?? "None";
            log.Write($"ERROR *** codepage {page} -> encoding {PythonStrings.Repr(codec)} -> {type}: {error.Message}\n");
            throw;
        }
    }
}
