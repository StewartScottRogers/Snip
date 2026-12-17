namespace Snip.Miller.Formats.Abstractions;

[TestClass]
public sealed class WriterSeparatorsTests
{
    private static readonly FormatSeparatorDefaults Defaults = new(",", "=", "\n", AllowRepeatFieldSeparator: false);

    [TestMethod]
    public void Resolve_NoOptions_TakesDefaults()
    {
        WriterSeparators separators = WriterSeparators.Resolve(new RecordWriterOptions(), Defaults);

        Assert.AreEqual(",|=|\n", $"{separators.Field}|{separators.Pair}|{separators.Record}");
    }

    [TestMethod]
    public void Resolve_Options_TakesOptions()
    {
        WriterSeparators separators = WriterSeparators.Resolve(new RecordWriterOptions { FieldSeparator = ";", PairSeparator = ":", RecordSeparator = "\r\n" }, Defaults);

        Assert.AreEqual(";|:|\r\n", $"{separators.Field}|{separators.Pair}|{separators.Record}");
    }

    [TestMethod]
    public void Resolve_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => WriterSeparators.Resolve(null!, Defaults));
    }

    [TestMethod]
    public void Resolve_NullDefaults_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => WriterSeparators.Resolve(new RecordWriterOptions(), null!));
    }
}
