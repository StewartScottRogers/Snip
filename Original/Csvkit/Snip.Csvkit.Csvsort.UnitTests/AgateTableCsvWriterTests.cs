using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvsort.UnitTests;

/// <summary><c>Table.to_csv</c> and each type's <c>csvify</c> (<c>agate/data_types/base.py</c>, <c>date.py</c>, <c>date_time.py</c>).</summary>
[TestClass]
public sealed class AgateTableCsvWriterTests
{
    [TestMethod]
    public void Csvify_Values_WritesStrOrIsoformat()
    {
        object?[] values = [null, "x", true, false, PythonDecimal.Parse("1.50"), new PythonDate(new DateOnly(2020, 1, 2)), new PythonDateTime(new DateTime(2020, 1, 2, 3, 4, 5), null), new PythonTimeDelta(0, 90, 0)];

        string?[] texts = [.. values.Select(AgateTableCsvWriter.Csvify)];

        CollectionAssert.AreEqual(new[] { null, "x", "True", "False", "1.50", "2020-01-02", "2020-01-02T03:04:05", "0:01:30" }, texts);
    }

    [TestMethod]
    public void Write_Table_WritesNamesThenRows()
    {
        using StringWriter output = new();
        AgateTable table = new(["a", "b"], [new AgateText(), new AgateText()], [["x", null]]);

        AgateTableCsvWriter.Write(table, output, lineNumbers: false);

        Assert.AreEqual("a,b\nx,\n", output.ToString());
    }
}
