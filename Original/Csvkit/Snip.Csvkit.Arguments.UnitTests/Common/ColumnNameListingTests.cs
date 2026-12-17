using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Arguments.UnitTests.Common;

/// <summary>Pins csvkit 2.2.0's <c>print_column_names</c> (<c>csvkit/cli.py</c> lines 435-451): <c>'%3i: %s'</c> per column.</summary>
[TestClass]
public sealed class ColumnNameListingTests
{
    private static string Print(string[] options, params string[] lines)
    {
        CommonArguments arguments = CommonTestParser.Parse(options);
        using StringWriter output = new();
        ColumnNameListing.Print(arguments, arguments.ExtractCsvReaderArguments(), lines, output);
        return output.ToString();
    }

    [TestMethod]
    public void Print_HeaderRow_NumbersFromOne()
    {
        string listing = Print([], "id,name\n", "1,a\n");

        Assert.AreEqual("  1: id\n  2: name\n", listing);
    }

    [TestMethod]
    public void Print_Zero_NumbersFromZero()
    {
        string listing = Print(["--zero"], "id,name\n");

        Assert.AreEqual("  0: id\n  1: name\n", listing);
    }

    [TestMethod]
    public void Print_SkipLines_ListsTheRowAfterTheSkippedLines()
    {
        string listing = Print(["-K", "1"], "# notice\n", "id\n");

        Assert.AreEqual("  1: id\n", listing);
    }

    [TestMethod]
    public void Print_ThousandColumns_WidensPastThreeDigits()
    {
        string header = string.Join(",", Enumerable.Range(0, 1000).Select(index => "c")) + "\n";

        string listing = Print([], header);

        StringAssert.StartsWith(listing, "  1: c\n");
        StringAssert.Contains(listing, "\n 99: c\n100: c\n");
        StringAssert.EndsWith(listing, "\n1000: c\n");
    }

    [TestMethod]
    public void Print_NoHeaderRow_RaisesRequiredHeaderError()
    {
        RequiredHeaderException error = Assert.ThrowsExactly<RequiredHeaderException>(() => Print(["-H"], "a\n"));

        Assert.AreEqual("You cannot use --no-header-row with the -n or --names options.", error.Message);
        Assert.AreEqual("csvkit.exceptions.RequiredHeaderError", error.TypeName);
    }

    [TestMethod]
    public void Print_EmptyInput_RaisesStopIteration()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Print([]));

        Assert.AreEqual("StopIteration", error.TypeName);
    }

    [TestMethod]
    public void Print_NullArguments_Throws()
    {
        CommonArguments arguments = CommonTestParser.Parse();
        CsvReaderArguments reader = arguments.ExtractCsvReaderArguments();
        using StringWriter output = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => ColumnNameListing.Print(null!, reader, [], output));
        Assert.ThrowsExactly<ArgumentNullException>(() => ColumnNameListing.Print(arguments, null!, [], output));
        Assert.ThrowsExactly<ArgumentNullException>(() => ColumnNameListing.Print(arguments, reader, [], null!));
    }
}
