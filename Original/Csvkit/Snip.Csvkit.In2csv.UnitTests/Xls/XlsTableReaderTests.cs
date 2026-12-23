using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.In2csv.Xls;
using static Snip.Csvkit.In2csv.UnitTests.Xls.XlsFixture;

namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary><see cref="XlsTableReader"/>: agate-excel 0.4.3's <c>from_xls</c>.</summary>
[TestClass]
public sealed class XlsTableReaderTests
{
    [TestMethod]
    public void Read_AColumnOfMixedTypes_IsText() => XlsRun.Writes(
        "m\n2023-03-15\nt\n2023-03-15 06:00:00\n\"\"\n1.5\n1\n15\n",
        OneSheet(Label(0, 0, "m"), Number(1, 0, 45000, 1), Label(2, 0, "t"), Number(3, 0, 45000.25, 1), Number(4, 0, 0, 1), Number(5, 0, 1.5), BooleanOrError(6, 0, 1, 0), BooleanOrError(7, 0, 15, 1)));

    [TestMethod]
    public void Read_NumbersPastADecimalsPlainForm_AreWrittenAsPythonDoes()
    {
        byte[] file = OneSheet(Label(0, 0, "d"), Number(1, 0, double.NaN), Number(2, 0, 1e300), Number(3, 0, 1e-7), Number(4, 0, -0.0));

        XlsRun.Writes("d\nNaN\n1E+300\n1E-7\n-0.0\n", file);
        XlsRun.Writes("d\nnan\n1e+300\n1e-07\n-0.0\n", file, "-I");
    }

    [TestMethod]
    public void Read_HeadersThatAreNotText_AreTheirStr() => XlsRun.Writes(
        "1.5,1,45000.0\n1.0,,\n",
        OneSheet(Number(0, 0, 1.5), BooleanOrError(0, 1, 1, 0), Number(0, 2, 45000, 1), Number(1, 0, 1)));

    [TestMethod]
    public void Read_AHeaderOfNoText_IsNoName()
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(["x.xls"], TextReader.Null, new Dictionary<string, byte[]> { ["x.xls"] = OneSheet(Number(1, 0, 1)) }, out _);

        Assert.AreEqual("a\n1.0\n", output);
        Assert.StartsWith("agate/utils.py:272: UnnamedColumnWarning: Column 0 has no name. Using \"a\".\n", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Read_AnEmptySheet_WritesAnEmptyLine() => XlsRun.Writes("\n", OneSheet());

    [TestMethod]
    [DataRow("9")]
    [DataRow("-9")]
    public void Read_AHeaderRowOutsideTheSheet_RaisesIndexError(string skipLines) => XlsRun.Fails("IndexError: list index out of range", Book, options: ["-K", skipLines]);

    [TestMethod]
    public void Read_NegativeSkipLines_CountFromTheEnd() => XlsRun.Writes(
        "Zo\u00e9,2.5,45000.0,45000.5,0,42\nname,amount,born,stamp,ok,err\nAlice,1.0,2023-01-01,2023-01-01 18:00:00,1,7\nZo\u00e9,2.5,2023-03-15,2023-03-15 12:00:00,0,42\n",
        Book,
        "-K", "-1");

    [TestMethod]
    public void ReadMany_ALaterTable_TakesItsCellsTypes()
    {
        byte[][] second =
        [
            .. new[] { "n", "d", "dt", "b", "e", "x", "mix", "t" }.Select((name, column) => Label(0, column, name)),
            Number(1, 0, 1e20), Number(2, 0, 0.1), Number(1, 1, 45000, 1), Number(1, 2, 45000.5, 1), Number(2, 2, 45000, 1), BooleanOrError(1, 3, 1, 0),
            BooleanOrError(1, 4, 42, 1), Number(1, 6, 1), Label(2, 6, "n/a"), Number(3, 6, 45000.5, 1), Label(1, 7, " none "), Label(2, 7, "3"),
        ];
        byte[] file = CompoundFile(Stream([CellFormat(0), CellFormat(14)], ("A", [Label(0, 0, "a"), Number(1, 0, 1)]), ("B", second)));

        IReadOnlyDictionary<string, string> files = WriteSheets(file, "--write-sheets", "-");

        Assert.AreEqual("a\n1.0\n", files["x_0.csv"]);
        Assert.AreEqual("n,d,dt,b,e,x,mix,t\n1E+20,2023-03-15,2023-03-15T12:00:00,True,42,,1.0,\n0.1,,2023-03-15T00:00:00,,,,,3\n,,,,,,2023-03-15 12:00:00,\n", files["x_1.csv"]);
    }

    [TestMethod]
    public void ReadMany_ALaterTableWithoutRowsOrNames_RaisesValueError()
    {
        byte[] file = CompoundFile(Stream([], ("A", [Label(0, 0, "a")]), ("B", [Label(0, 0, "a")])));

        XlsRun.Fails("ValueError: column_names and column_types must be the same length.", file, "\n", "-H", "-K", "1", "--write-sheets", "-");
    }

    [TestMethod]
    public void ReadMany_TwoSheetsOfOneName_KeepTheLastRead()
    {
        byte[] file = CompoundFile(Stream([], ("A", [Label(0, 0, "a"), Number(1, 0, 1)]), ("A", [Label(0, 0, "b"), Number(1, 0, 1)])));

        Assert.AreEqual("b\n1.0\n", WriteSheets(file, "--write-sheets", "0,1").Values.Single());
        Assert.AreEqual("a\n1.0\n", WriteSheets(file, "--write-sheets", "-").Values.Single());
    }

    [TestMethod]
    [DataRow(5, 1000, "the xls file's sheets have more cells than snip allows")]
    [DataRow(1000, 5, "the xls file's sheets hold more text than snip allows")]
    public void Read_MoreThanTheLimitsAllow_RaisesMemoryError(int cells, int characters, string message)
    {
        XlsLimits limits = new(8, 1 << 20, cells, characters);
        XlsWorkbook book = XlsWorkbook.Open(OneSheet(Label(0, 0, "h"), Label(1, 0, "four"), Label(6, 0, "four")), null, TextWriter.Null, limits);
        XlsReadOptions options = new(0, true, CsvkitColumnTypes.Get(new CsvkitTypeArguments()).PossibleTypes, new AgateWarnings(TextWriter.Null, false), limits);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => XlsTableReader.Read(book, null, options));

        Assert.AreEqual("MemoryError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [Timeout(60000, CooperativeCancellation = true)]
    public void ReadMany_SheetsOfOneCellInTheLastCorner_EndInAnErrorInsteadOfTakingAllMemory()
    {
        (string, byte[][])[] sheets = [("First", [Label(0, 0, "a")]), .. Enumerable.Range(0, 100).Select(number => (number.ToString(CultureInfo.InvariantCulture), new[] { Number(65535, 255, 1) }))];
        byte[] file = CompoundFile(Stream([], sheets));

        XlsRun.Writes("First\n" + string.Concat(Enumerable.Range(0, 100).Select(number => $"{number}\n")), file, "-n");
        Assert.AreEqual(2 * 65536L * 256, XlsLimits.Default.Cells);
    }

    private static IReadOnlyDictionary<string, string> WriteSheets(byte[] file, params string[] options)
    {
        (int exitCode, _, string error) = In2csvRunner.Run([.. options, "x.xls"], TextReader.Null, new Dictionary<string, byte[]> { ["x.xls"] = file }, out IReadOnlyDictionary<string, string> files);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
        return files.ToDictionary(pair => pair.Key, pair => pair.Value.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparer.Ordinal);
    }
}
