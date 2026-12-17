using System.Collections;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins CPython 3.14's <c>csv.DictReader</c> (<c>Lib/csv.py</c>), which agate's <c>DictReader</c> subclasses unchanged.</summary>
[TestClass]
public sealed class CsvDictReaderTests
{
    [TestMethod]
    public void ReadRow_HeaderThenRows_MapsSkipsBlanksAndFillsShortAndLongRows()
    {
        CsvDictReader reader = new(Reader("a,b\n1,2\n\n3\n4,5,6\n"));

        string first = Show(reader.ReadRow());
        string shortRow = Show(reader.ReadRow());
        string longRow = Show(reader.ReadRow());

        Assert.AreEqual("a=1;b=2", first);
        Assert.AreEqual("a=3;b=<None>", shortRow);
        Assert.AreEqual("a=4;b=5;<None>=[6]", longRow);
        Assert.AreEqual(5, reader.LineNumber);
        Assert.IsNull(reader.ReadRow());
    }

    [TestMethod]
    public void ReadRow_GivenFieldNamesRestKeyAndRestValue_UsesThem()
    {
        CsvDictReader reader = new(Reader("1\n1,2,3\n"), ["x", "y"], restKey: "rest", restValue: "-");

        string shortRow = Show(reader.ReadRow());
        string longRow = Show(reader.ReadRow());

        Assert.AreEqual("x=1;y=-", shortRow);
        Assert.AreEqual("x=1;y=2;rest=[3]", longRow);
        Assert.AreEqual("rest", reader.RestKey);
        Assert.AreEqual("-", reader.RestValue);
    }

    [TestMethod]
    public void ReadRow_RepeatedFieldName_KeepsFirstPlaceAndLastValue()
    {
        CsvDictReader reader = new(Reader("a,b,a\n1,2,3\n"));

        Assert.AreEqual("a=3;b=2", Show(reader.ReadRow()));
    }

    [TestMethod]
    public void ReadRow_OnlyBlankLinesAfterHeader_ReturnsNull()
    {
        CsvDictReader reader = new(Reader("a\n\n\n"));

        Assert.IsNull(reader.ReadRow());
    }

    [TestMethod]
    public void FieldNames_EmptyInput_IsNull()
    {
        CsvDictReader reader = new(Reader(string.Empty));

        Assert.IsNull(reader.FieldNames);
        Assert.IsNull(reader.ReadRow());
    }

    [TestMethod]
    public void FieldNames_Set_ReplacesTheKeys()
    {
        CsvDictReader reader = new(Reader("a,b\n1,2\n"));
        _ = reader.FieldNames;

        reader.FieldNames = ["p", "q"];

        Assert.AreEqual("p=1;q=2", Show(reader.ReadRow()));
    }

    [TestMethod]
    public void ReadRow_NoFieldNamesButALaterRecord_RaisesNoneTypeNotIterable()
    {
        CsvDictReader reader = new(new CsvReader(new EmptyThenOneLine(), CsvDialect.Create(new CsvDialectOptions())));

        PythonException error = Assert.ThrowsExactly<PythonException>(() => reader.ReadRow());

        Assert.AreEqual("TypeError", error.TypeName);
        Assert.AreEqual("'NoneType' object is not iterable", error.Message);
    }

    private static CsvReader Reader(string text) =>
        new(PythonTextLines.SplitKeepingLineEnds(text), CsvDialect.Create(new CsvDialectOptions()));

    private static string Show(IReadOnlyList<KeyValuePair<object?, object?>>? row) =>
        string.Join(";", row!.Select(pair => $"{ShowValue(pair.Key)}={ShowValue(pair.Value)}"));

    private static string ShowValue(object? value) => value switch
    {
        null => "<None>",
        IEnumerable<object?> list when value is not string => "[" + string.Join(",", list) + "]",
        _ => value.ToString()!,
    };

    /// <summary>An input whose iterator ends once and then yields a line, as a Python iterator may.</summary>
    private sealed class EmptyThenOneLine : IEnumerable<string>
    {
        public IEnumerator<string> GetEnumerator() => new Lines();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private sealed class Lines : IEnumerator<string>
        {
            private int calls;

            public string Current => "x\n";

            object IEnumerator.Current => Current;

            public bool MoveNext() => ++calls == 2;

            public void Reset()
            {
            }

            public void Dispose()
            {
            }
        }
    }
}
