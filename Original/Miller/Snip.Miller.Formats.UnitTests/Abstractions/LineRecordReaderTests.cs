using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

[TestClass]
public sealed class LineRecordReaderTests
{
    private static readonly LineRecordReader Reader = new(
        ReaderSettings.Resolve(new RecordReaderOptions(), new FormatSeparatorDefaults(",", "=", "\n", AllowRepeatFieldSeparator: false)),
        _ => new MillerMap());

    [TestMethod]
    public void ReadRecords_NullInput_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => Reader.ReadRecords(null!, TextWriter.Null));
    }

    [TestMethod]
    public void ReadRecords_NullCommentOutput_Throws()
    {
        using StringReader input = new("a");

        Assert.ThrowsExactly<ArgumentNullException>(() => Reader.ReadRecords(input, null!));
    }
}
