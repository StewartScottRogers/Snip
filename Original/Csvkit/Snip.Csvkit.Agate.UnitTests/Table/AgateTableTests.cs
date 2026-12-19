using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary><c>Table.__init__</c> with a <c>TypeTester</c> (<c>agate/table/__init__.py</c> lines 73-142), <c>_fork</c> and <c>to_csv</c>.</summary>
[TestClass]
public sealed class AgateTableTests
{
    private static AgateTypeTester Tester(bool noInference = false) =>
        CsvkitColumnTypes.Get(new CsvkitTypeArguments(NoInference: noInference), new FixedClock());

    [TestMethod]
    public void Create_FloatsThatAreNumbers_MakeANumberColumn()
    {
        AgateTable table = Create([[1.0, "x"], [2.5, "y"]], ["n", "s"]);

        Assert.IsInstanceOfType<AgateNumber>(table.ColumnTypes[0]);
        Assert.AreEqual("1.0", table.Rows[0][0]!.ToString());
    }

    [TestMethod]
    public void Create_FloatBesideADate_MakesTextNotDate()
    {
        AgateTable table = Create([[1.0], ["2020-01-01"]], ["d"]);

        Assert.IsInstanceOfType<AgateText>(table.ColumnTypes[0]);
        Assert.AreEqual("1.0", table.Rows[0][0]);
    }

    [TestMethod]
    public void Create_FloatWithoutInference_StaysText()
    {
        AgateTable table = Create([[1.0]], ["n"], Tester(noInference: true));

        Assert.IsInstanceOfType<AgateText>(table.ColumnTypes[0]);
    }

    [TestMethod]
    public void Create_ShortRow_IsPaddedWithNone()
    {
        AgateTable table = Create([["a"], ["b", 2.0]], ["s", "n"]);

        Assert.IsInstanceOfType<AgateNumber>(table.ColumnTypes[1]);
        Assert.IsNull(table.Rows[0][1]);
    }

    [TestMethod]
    [DataRow(null, DisplayName = "No header")]
    [DataRow(new string[0], DisplayName = "An empty header")]
    public void Create_NoNames_NamesTheColumnsByLetterWithAWarning(string[]? header)
    {
        using StringWriter error = new();

        AgateTable table = AgateTable.Create([["x"]], header, Tester(), new AgateWarnings(error, false), AgateWarningSite.FromCsvTable);

        CollectionAssert.AreEqual(new[] { "a" }, table.ColumnNames.ToArray());
        Assert.AreEqual(
            "agate/table/from_csv.py:104: RuntimeWarning: Column names not specified. \"('a',)\" will be used as names.\n  return Table(rows, column_names, column_types, row_names=row_names)\n",
            error.ToString());
    }

    [TestMethod]
    public void Create_NoNamesAndNoRows_HasNoColumns()
    {
        using StringWriter error = new();

        AgateTable table = AgateTable.Create([], [], Tester(), new AgateWarnings(error, false), AgateWarningSite.FromCsvTable);

        Assert.IsEmpty(table.ColumnNames);
        Assert.IsEmpty(table.Rows);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void Create_RowLongerThanTheNames_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Create([["1"], ["1", "2"]], ["a"]));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("Row 1 has 2 values, but Table only has 1 columns.", error.Message);
    }

    [TestMethod]
    public void Fork_RepeatedNames_DeduplicatesThem()
    {
        using StringWriter error = new();
        AgateText text = new();

        AgateTable table = AgateTable.Fork(["a", "a"], [text, text], [["x", "y"]], new AgateWarnings(error, false));

        CollectionAssert.AreEqual(new[] { "a", "a_2" }, table.ColumnNames.ToArray());
        StringAssert.Contains(error.ToString(), "Column will be renamed to \"a_2\".");
    }

    [TestMethod]
    public void WriteCsv_Values_WritesStrOrIsoformat()
    {
        using StringWriter output = new();
        object?[] values = [null, "x", true, false, PythonDecimal.Parse("1.50"), new PythonDate(new DateOnly(2020, 1, 2)), new PythonDateTime(new DateTime(2020, 1, 2, 3, 4, 5), null), new PythonTimeDelta(0, 90, 0)];
        AgateTable table = new([.. values.Select((_, i) => AgateColumnNames.LetterName(i))], [.. values.Select(_ => new AgateText())], [values]);

        table.WriteCsv(output, lineNumbers: false);

        Assert.AreEqual("a,b,c,d,e,f,g,h\n,x,True,False,1.50,2020-01-02,2020-01-02T03:04:05,0:01:30\n", output.ToString());
    }

    [TestMethod]
    public void WriteCsv_LineNumbers_NumbersEachRow()
    {
        using StringWriter output = new();
        AgateTable table = new(["a"], [new AgateText()], [["x"], ["y"]]);

        table.WriteCsv(output, lineNumbers: true);

        Assert.AreEqual("line_number,a\n1,x\n2,y\n", output.ToString());
    }

    private static AgateTable Create(IReadOnlyList<IReadOnlyList<object?>> rows, IReadOnlyList<object?> names, AgateTypeTester? tester = null) =>
        AgateTable.Create(rows, names, tester ?? Tester(), new AgateWarnings(TextWriter.Null, false), AgateWarningSite.FromCsvTable);

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 18, 0, 0, 0, TimeSpan.Zero);
    }
}
