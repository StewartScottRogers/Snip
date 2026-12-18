using System.Text;

namespace Snip.Fzf.Source.Reading;

[TestClass]
public sealed class FzfRecordSplitterTests
{
    [TestMethod]
    public void Split_NullRecords_Throws()
    {
        FzfRecordSplitter splitter = new((byte)'\n', trimsCarriageReturn: false);

        Assert.ThrowsExactly<ArgumentNullException>(() => splitter.Split("a\n"u8, null!));
    }

    [TestMethod]
    public void Split_PieceWithoutDelimiter_KeepsItUnfinished()
    {
        FzfRecordSplitter splitter = new((byte)'\n', trimsCarriageReturn: false);
        List<byte[]> records = [];

        splitter.Split("abc"u8, records);

        Assert.IsEmpty(records);
        Assert.AreEqual(3, splitter.UnfinishedLength);
    }

    [TestMethod]
    public void Split_DelimiterInLaterPiece_JoinsTheRecord()
    {
        FzfRecordSplitter splitter = new((byte)'\n', trimsCarriageReturn: false);
        List<byte[]> records = [];

        splitter.Split("ab"u8, records);
        splitter.Split("c\nd"u8, records);

        CollectionAssert.AreEqual(new[] { "abc" }, Texts(records));
        Assert.AreEqual(1, splitter.UnfinishedLength);
    }

    [TestMethod]
    public void Split_CarriageReturnOnlyRecordWhenTrimming_GivesAnEmptyRecord()
    {
        FzfRecordSplitter splitter = new((byte)'\n', trimsCarriageReturn: true);
        List<byte[]> records = [];

        splitter.Split("\r\n\n"u8, records);

        CollectionAssert.AreEqual(new[] { string.Empty, string.Empty }, Texts(records));
    }

    [TestMethod]
    public void TakeLast_NothingAfterLastDelimiter_ReturnsNull()
    {
        FzfRecordSplitter splitter = new((byte)'\n', trimsCarriageReturn: false);
        splitter.Split("a\n"u8, []);

        Assert.IsNull(splitter.TakeLast());
    }

    [TestMethod]
    public void TakeLast_UnfinishedRecord_ReturnsItAsReadAndEmpties()
    {
        FzfRecordSplitter splitter = new((byte)'\n', trimsCarriageReturn: true);
        splitter.Split("a\nb\r"u8, []);

        byte[]? last = splitter.TakeLast();

        Assert.AreEqual("b\r", Encoding.Latin1.GetString(last!));
        Assert.AreEqual(0, splitter.UnfinishedLength);
        Assert.IsNull(splitter.TakeLast());
    }

    private static string[] Texts(List<byte[]> records) => [.. records.Select(record => Encoding.Latin1.GetString(record))];
}
