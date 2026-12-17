using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins agate 1.14.2's <c>agate.csv.Reader</c> (<c>agate/csv_py3.py</c>, <c>Reader.__next__</c>).</summary>
[TestClass]
public sealed class AgateCsvReaderTests
{
    [TestMethod]
    public void ReadRow_LineNumbersWithHeader_NamesTheColumnAndCountsFromOne()
    {
        AgateCsvReader reader = new(PythonTextLines.SplitKeepingLineEnds("a,b\n1,2\n"), new CsvDialectOptions(), lineNumbers: true);

        CollectionAssert.AreEqual(new object?[] { "line_numbers", "a", "b" }, reader.ReadRow()!.ToArray());
        CollectionAssert.AreEqual(new object?[] { "1", "1", "2" }, reader.ReadRow()!.ToArray());
        Assert.IsNull(reader.ReadRow());
        Assert.IsTrue(reader.Header);
        Assert.IsTrue(reader.LineNumbers);
    }

    [TestMethod]
    public void ReadRow_LineNumbersWithoutHeader_NumbersEveryRecord()
    {
        AgateCsvReader reader = new(PythonTextLines.SplitKeepingLineEnds("a,b\n1,2\n"), new CsvDialectOptions(), lineNumbers: true, header: false);

        CollectionAssert.AreEqual(new object?[] { "1", "a", "b" }, reader.ReadRow()!.ToArray());
        CollectionAssert.AreEqual(new object?[] { "2", "1", "2" }, reader.ReadRow()!.ToArray());
    }

    [TestMethod]
    public void ReadRow_NoLineNumbers_ReadsPlainRecords()
    {
        AgateCsvReader reader = new(PythonTextLines.SplitKeepingLineEnds("a;b\n"), new CsvDialectOptions { Delimiter = ";" });

        CollectionAssert.AreEqual(new object?[] { "a", "b" }, reader.ReadRow()!.ToArray());
        Assert.AreEqual(';', reader.Dialect.Delimiter);
        Assert.AreEqual(1, reader.LineNumber);
    }

    [TestMethod]
    public void ReadRow_FieldOverTheLimit_RaisesAgatesFieldSizeLimitError()
    {
        AgateCsvReader reader = new(PythonTextLines.SplitKeepingLineEnds("a\nabcd\n"), new CsvDialectOptions(), fieldSizeLimit: 3);
        _ = reader.ReadRow();

        AgateFieldSizeLimitException error = Assert.ThrowsExactly<AgateFieldSizeLimitException>(() => reader.ReadRow());

        Assert.AreEqual(
            "CSV contains a field longer than the maximum length of 3 characters on line 2. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE.",
            error.Message);
        Assert.AreEqual(3, error.Limit);
        Assert.AreEqual(2, error.LineNumber);
    }

    [TestMethod]
    public void ReadRow_ZeroFieldSizeLimit_KeepsTheDefault()
    {
        AgateCsvReader reader = new([new string('a', 131073)], new CsvDialectOptions(), fieldSizeLimit: 0);

        AgateFieldSizeLimitException error = Assert.ThrowsExactly<AgateFieldSizeLimitException>(() => reader.ReadRow());

        Assert.AreEqual(131072, error.Limit);
    }

    [TestMethod]
    public void ReadRow_OtherCsvError_PassesThrough()
    {
        AgateCsvReader reader = new(["\"a\"b\n"], new CsvDialectOptions { Strict = true });

        CsvException error = Assert.ThrowsExactly<CsvException>(() => reader.ReadRow());

        Assert.AreEqual("',' expected after '\"'", error.Message);
    }
}
