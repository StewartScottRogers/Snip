using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins agate 1.14.2's <c>agate.csv.Writer</c> (<c>agate/csv_py3.py</c>, <c>Writer.writerow</c>).</summary>
[TestClass]
public sealed class AgateCsvWriterTests
{
    [TestMethod]
    public void WriteRow_NoLineTerminatorGiven_EndsWithNewline()
    {
        using StringWriter output = new();
        AgateCsvWriter writer = new(output, new CsvDialectOptions());

        writer.WriteRow(["a", "b"]);

        Assert.AreEqual("a,b\n", output.ToString());
        Assert.AreEqual("\n", writer.Dialect.LineTerminator);
        Assert.IsFalse(writer.LineNumbers);
    }

    [TestMethod]
    public void WriteRow_LineTerminatorGiven_KeepsIt()
    {
        using StringWriter output = new();

        new AgateCsvWriter(output, new CsvDialectOptions { LineTerminator = "\r\n" }).WriteRow(["a"]);

        Assert.AreEqual("a\r\n", output.ToString());
    }

    [TestMethod]
    public void WriteRows_LineNumbers_PutsLineNumberThenCountsFirst()
    {
        using StringWriter output = new();
        AgateCsvWriter writer = new(output, new CsvDialectOptions { Quoting = CsvQuoting.NonNumeric }, lineNumbers: true);

        writer.WriteRows([["a"], ["b"], ["c"]]);

        Assert.AreEqual("\"line_number\",\"a\"\n1,\"b\"\n2,\"c\"\n", output.ToString());
    }

    [TestMethod]
    public void WriteRow_CarriageReturnInText_WritesNewlineQuoted()
    {
        using StringWriter output = new();

        new AgateCsvWriter(output, new CsvDialectOptions()).WriteRow(["a\rb", 1]);

        Assert.AreEqual("\"a\nb\",1\n", output.ToString());
    }
}
