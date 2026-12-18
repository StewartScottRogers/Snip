using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Csvlook.UnitTests;

/// <summary>agate 1.14.2's <c>Table.from_csv</c> (agate/table/from_csv.py lines 7-107).</summary>
[TestClass]
public sealed class AgateCsvTableTests
{
    [TestMethod]
    public void Read_RowLimitPastSysMaxsize_RaisesValueError()
    {
        AgateCsvTableOptions options = Options(rowLimit: BigInteger.Pow(2, 63));

        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateCsvTable.Read(["a\n", "1\n"], false, options, _ => { }, true));

        Assert.AreEqual("Stop argument for islice() must be None or an integer: 0 <= x <= sys.maxsize.", error.Message);
    }

    [TestMethod]
    public void Read_RowLimitBeyondIntRange_ReadsEveryRow()
    {
        AgateCsvTableOptions options = Options(rowLimit: long.MaxValue);

        AgateTable table = AgateCsvTable.Read(["a\n", "1\n", "2\n"], false, options, _ => { }, true);

        Assert.HasCount(2, table.Rows);
    }

    [TestMethod]
    public void Read_StandardInputChunkCutsACharacter_DropsIt()
    {
        string skipped = new string('x', AgateCsvTable.TextChunkSize - 2) + "\n";
        string afterChunk = "\U0001F600a;b\n" + string.Concat(Enumerable.Repeat("x;z\n", 3));
        AgateCsvTableOptions options = Options(skipLines: 1, sniffLimit: 1024);
        List<PythonWarning> warnings = [];

        AgateCsvTable.Read([skipped, .. CsvkitLines(afterChunk)], true, options, warnings.Add, true);

        Assert.IsEmpty(warnings);
    }

    private static string[] CsvkitLines(string text) => [.. text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line + "\n")];

    private static AgateCsvTableOptions Options(BigInteger? rowLimit = null, int skipLines = 0, BigInteger? sniffLimit = null) =>
        new(skipLines, sniffLimit ?? 0, rowLimit, new AgateTypeTester(), false, new CsvReaderArguments(new CsvDialectOptions(), null, null));
}
