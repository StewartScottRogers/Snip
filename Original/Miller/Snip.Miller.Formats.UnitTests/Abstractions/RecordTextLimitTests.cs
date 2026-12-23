using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>A text one character longer than the limit stops with a message; the limit is lowered here from the longest .NET string.</summary>
[TestClass]
public sealed class RecordTextLimitTests
{
    private const string TooLong = "mlr: the input holds a text of more than 8 characters, which is too long.";

    private static string? FailureOf(Action read) => Assert.ThrowsExactly<MillerFormatException>(read).Message;

    [TestMethod]
    public void CheckRoom_CsvLine_HoldsTheLimitAndNoMore()
    {
        Assert.AreEqual("1234567\n", Csv("1234567\n").ReadLine());
        Assert.AreEqual(TooLong, FailureOf(() => Csv("12345678\n").ReadLine()));
    }

    [TestMethod]
    public void CheckRoom_CsvFieldOverManyLines_HoldsTheLimitAndNoMore()
    {
        Assert.AreEqual("123\n456\n", ReadRecord(Csv("\"123\n456\n\"\n"))[0]);
        Assert.AreEqual(TooLong, FailureOf(() => ReadRecord(Csv("\"123\n456\n7\n\"\n"))));
    }

    [TestMethod]
    [DataRow("\"12345678\"", "\"123456789\"")]
    [DataRow("\"1234567\\n\"", "\"12345678\\n\"")]
    [DataRow("12345678", "123456789")]
    [DataRow("123456.8", "12345678.9")]
    public void CheckRoom_JsonValue_HoldsTheLimitAndNoMore(string fits, string tooLong)
    {
        Assert.AreEqual(8, Json(fits).ParseValue().OutputText.Length);
        Assert.AreEqual(TooLong, FailureOf(() => Json(tooLong).ParseValue()));
    }

    [TestMethod]
    public void CheckRoom_JsonLineWithComments_HoldsTheLimitAndNoMore()
    {
        using JsonCommentFilter fits = new(new StringReader("1234567\n"), "#", null) { LongestText = 8 };
        using JsonCommentFilter tooLong = new(new StringReader("12345678\n"), "#", null) { LongestText = 8 };

        Assert.AreEqual("1234567\n", fits.ReadToEnd());
        Assert.AreEqual(TooLong, FailureOf(() => tooLong.ReadToEnd()));
    }

    private static CsvFieldReader Csv(string text) => new(new StringReader(text), ',', new CsvReaderOptions()) { LongestText = 8 };

    private static JsonValueParser Json(string text) => new(new StringReader(text)) { LongestText = 8 };

    private static List<string> ReadRecord(CsvFieldReader reader) => reader.ParseRecord(reader.ReadLine()!);
}
