using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>agate 1.14.2's <c>DictWriter</c> over CPython 3.14's <c>csv.DictWriter</c> (<c>Lib/csv.py</c>).</summary>
[TestClass]
public sealed class AgateCsvDictWriterTests
{
    [TestMethod]
    public void WriteRow_KeyNotInFieldNames_RaisesValueErrorWithTheKeysRepr()
    {
        using StringWriter output = new();
        AgateCsvDictWriter writer = new(output, ["a"], lineNumbers: false);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => writer.WriteRow([new("a", "1"), new("it's", "2")]));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("dict contains fields not in fieldnames: \"it's\"", error.Message);
        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    public void WriteRow_NoneKeyNotInFieldNames_WritesNoneInTheMessage()
    {
        using StringWriter output = new();
        AgateCsvDictWriter writer = new(output, ["a"], lineNumbers: false);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => writer.WriteRow([new(null, "1")]));

        Assert.AreEqual("dict contains fields not in fieldnames: None", error.Message);
    }

    [TestMethod]
    public void WriteRow_MissingKeyAndNoneValue_WritesEmptyFields()
    {
        using StringWriter output = new();
        AgateCsvDictWriter writer = new(output, ["a", "b", "c"], lineNumbers: false);

        writer.WriteRow([new("b", null), new("a", "x\ry")]);

        Assert.AreEqual("\"x\ny\",,\n", output.ToString());
    }

    [TestMethod]
    public void WriteHeader_LineNumbersAndAFieldNamedLineNumber_NumbersBothColumns()
    {
        using StringWriter output = new();
        List<object?> fieldNames = ["line_number", "a"];
        AgateCsvDictWriter writer = new(output, fieldNames, lineNumbers: true);

        writer.WriteHeader();
        writer.WriteRow([new("line_number", "own"), new("a", "1")]);

        Assert.AreEqual("line_number,line_number,a\n1,1,1\n", output.ToString());
        Assert.HasCount(3, fieldNames);
    }

    [TestMethod]
    public void Assign_ExistingKey_KeepsItsPlaceAndTakesTheNewValue()
    {
        List<KeyValuePair<object?, object?>> dictionary = [new("a", "1"), new("b", "2")];

        AgateCsvDictWriter.Assign(dictionary, "a", "3");

        CollectionAssert.AreEqual(new KeyValuePair<object?, object?>[] { new("a", "3"), new("b", "2") }, dictionary);
    }
}
