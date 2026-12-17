using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Json;

/// <summary>Measured with mlr 6.24.0: <c>mlr --ijsonl --ojsonl cat</c> reads exactly as <c>--ijson</c> does.</summary>
[TestClass]
public sealed class JsonLinesRecordReaderTests
{
    [TestMethod]
    public void ReadRecords_ObjectsAcrossAndWithinLines_ReadsThemAll()
    {
        (string records, _) = RoundTrip.Run(new JsonLinesRecordReader(new RecordReaderOptions()), new JsonLinesRecordWriter(quoteAll: false), "{\"a\":1}\n\n{\"b\":\n2}{\"c\":3}\n[{\"d\":4}]");

        Assert.AreEqual("{\"a\": 1}\n{\"b\": 2}\n{\"c\": 3}\n{\"d\": 4}\n", records);
    }

    [TestMethod]
    public void ReadRecords_BrokenLine_ThrowsMillersMessage()
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => RoundTrip.Run(new JsonLinesRecordReader(new RecordReaderOptions()), new JsonLinesRecordWriter(quoteAll: false), "{\"a\":1\n"));

        Assert.AreEqual("mlr: JSON parser: unexpected premature EOF", exception.Message);
    }
}
