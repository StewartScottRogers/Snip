using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

[TestClass]
public sealed class ReaderSettingsTests
{
    private static readonly FormatSeparatorDefaults Defaults = new(",", "=", "\n", AllowRepeatFieldSeparator: false);

    [TestMethod]
    public void Resolve_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ReaderSettings.Resolve(null!, Defaults));
    }

    [TestMethod]
    public void Resolve_NullDefaults_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ReaderSettings.Resolve(new RecordReaderOptions(), null!));
    }

    [TestMethod]
    public void InferValue_InferType_DecidesTheValue()
    {
        ReaderSettings settings = ReaderSettings.Resolve(new RecordReaderOptions { InferType = MillerValue.FromString }, Defaults);

        MillerValue value = settings.InferValue("11");

        Assert.AreEqual(MillerValueKind.String, value.Kind);
    }

    [TestMethod]
    public void PutField_DedupeOff_OverwritesInPlace()
    {
        ReaderSettings settings = ReaderSettings.Resolve(new RecordReaderOptions { DedupeFieldNames = false }, Defaults);
        MillerMap record = new();
        settings.PutField(record, "a", MillerValue.FromInt(1));
        settings.PutField(record, "b", MillerValue.FromInt(2));

        settings.PutField(record, "a", MillerValue.FromInt(3));

        Assert.AreEqual("a,b", string.Join(",", record.Names));
        Assert.AreEqual(3L, record.Get("a").IntValue);
    }

    [TestMethod]
    public void PositionalName_Index_IsPositionFromOne()
    {
        Assert.AreEqual("10", ReaderSettings.PositionalName(9));
    }
}
