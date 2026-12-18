namespace Snip.Csvkit.Csvsql.UnitTests;

/// <summary>csvsql's <c>agate.Table.from_csv</c> call (csvsql.py lines 191-200).</summary>
[TestClass]
public sealed class CsvsqlTableReaderTests
{
    [TestMethod]
    public void Read_Null_Throws()
    {
        CsvsqlTableReader reader = new(new CsvsqlOptions { InputPaths = ["-"] }, new Arguments.Common.CsvReaderArguments(new Agate.Csv.CsvDialectOptions(), null, null), 0, TextWriter.Null, TimeProvider.System);

        Assert.ThrowsExactly<ArgumentNullException>(() => reader.Read(null!));
    }
}
