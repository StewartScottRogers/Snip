using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Arguments.UnitTests.Common;

/// <summary>
/// Pins csvkit 2.2.0's <c>_install_exception_handler</c> (<c>csvkit/cli.py</c> lines 332-350): the
/// <c>'&lt;Type&gt;: &lt;message&gt;'</c> line, the <c>UnicodeDecodeError</c> hint naming the encoding, and
/// exit status 1; and the traceback's last line <c>-v</c> keeps (ADR-0083).
/// </summary>
[TestClass]
public sealed class CsvkitExceptionHandlerTests
{
    [TestMethod]
    public void Report_ColumnIdentifierError_WritesTypeAndMessageAndExitsOne()
    {
        using StringWriter standardError = new();

        int exitCode = CsvkitExceptionHandler.Report(new ColumnIdentifierException("Column 0 is invalid. Columns are 1-based."), false, "utf-8-sig", standardError);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("ColumnIdentifierError: Column 0 is invalid. Columns are 1-based.\n", standardError.ToString());
    }

    [TestMethod]
    [DataRow("utf-8-sig")]
    [DataRow("latin1")]
    public void FormatReport_UnicodeDecodeError_NamesTheEncoding(string encoding)
    {
        string expected = $"Your file is not \"{encoding}\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n";

        Assert.AreEqual(expected, CsvkitExceptionHandler.FormatReport(new PythonException("UnicodeDecodeError", "x"), false, encoding));
        Assert.AreEqual(expected, CsvkitExceptionHandler.FormatReport(new DecoderFallbackException("x"), false, encoding));
    }

    [TestMethod]
    [DataRow(false, "Error: line contains NUL\n")]
    [DataRow(true, "_csv.Error: line contains NUL\n")]
    public void FormatReport_CsvError_UsesUnqualifiedNameUnlessVerbose(bool verbose, string expected)
    {
        Assert.AreEqual(expected, CsvkitExceptionHandler.FormatReport(new CsvException("line contains NUL"), verbose, "utf-8-sig"));
    }

    // The type and its message: agate 1.14.2's agate/exceptions.py lines 29-40.
    [TestMethod]
    [DataRow(false, "FieldSizeLimitError: ")]
    [DataRow(true, "agate.exceptions.FieldSizeLimitError: ")]
    public void FormatReport_FieldOverTheSizeLimit_NamesAgatesFieldSizeLimitError(bool verbose, string expectedStart)
    {
        string report = CsvkitExceptionHandler.FormatReport(new AgateFieldSizeLimitException(3, 2), verbose, "utf-8-sig");

        Assert.AreEqual(
            expectedStart + "CSV contains a field longer than the maximum length of 3 characters on line 2. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE.\n",
            report);
    }

    [TestMethod]
    [DataRow(false, "StopIteration: \n")]
    [DataRow(true, "StopIteration\n")]
    public void FormatReport_EmptyMessage_KeepsTheColonOnlyWithoutVerbose(bool verbose, string expected)
    {
        Assert.AreEqual(expected, CsvkitExceptionHandler.FormatReport(new PythonException("StopIteration", string.Empty), verbose, "utf-8-sig"));
    }

    [TestMethod]
    public void FormatReport_VerboseUnicodeDecodeError_ShowsTheError()
    {
        string report = CsvkitExceptionHandler.FormatReport(new PythonException("UnicodeDecodeError", "bad byte"), true, "utf-8-sig");

        Assert.AreEqual("UnicodeDecodeError: bad byte\n", report);
    }

    [TestMethod]
    public void FormatReport_DotNetException_UsesItsTypeName()
    {
        string report = CsvkitExceptionHandler.FormatReport(new InvalidOperationException("broken"), false, "utf-8-sig");

        Assert.AreEqual("InvalidOperationException: broken\n", report);
    }

    [TestMethod]
    public void Members_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvkitExceptionHandler.Report(new InvalidOperationException(), false, "utf-8", null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvkitExceptionHandler.FormatReport(null!, false, "utf-8"));
    }
}
