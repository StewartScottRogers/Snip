using Snip.Fzf.Options;

namespace Snip.Fzf.Source.Reading;

[TestClass]
public sealed class FzfReadSettingsTests
{
    [TestMethod]
    public void New_Defaults_ReadLinesInChunksOf1024WithinTenMilliseconds()
    {
        FzfReadSettings settings = new();

        Assert.AreEqual((byte)'\n', settings.Delimiter);
        Assert.IsFalse(settings.TrimsCarriageReturn);
        Assert.IsFalse(settings.HoldsUntilEnd);
        Assert.AreEqual(1024, settings.ChunkSize);
        Assert.AreEqual(TimeSpan.FromMilliseconds(10), settings.PublishInterval);
    }

    [TestMethod]
    public void New_ChunkSizeNotPositive_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new FzfReadSettings { ChunkSize = 0 });
    }

    [TestMethod]
    public void New_PublishIntervalNotPositive_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new FzfReadSettings { PublishInterval = TimeSpan.Zero });
    }

    [TestMethod]
    public void New_PositiveChunkSizeAndInterval_KeepsThem()
    {
        FzfReadSettings settings = new() { ChunkSize = 3, PublishInterval = TimeSpan.FromMilliseconds(50) };

        Assert.AreEqual(3, settings.ChunkSize);
        Assert.AreEqual(TimeSpan.FromMilliseconds(50), settings.PublishInterval);
    }

    [TestMethod]
    public void FromOptions_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfReadSettings.FromOptions(null!, onWindows: true));
    }

    [TestMethod]
    public void FromOptions_OnWindows_ReadsLinesAndDropsCarriageReturns()
    {
        FzfReadSettings settings = FzfReadSettings.FromOptions(new FzfOptions(), onWindows: true);

        Assert.AreEqual((byte)'\n', settings.Delimiter);
        Assert.IsTrue(settings.TrimsCarriageReturn);
        Assert.IsFalse(settings.HoldsUntilEnd);
    }

    [TestMethod]
    public void FromOptions_ElsewhereThanWindows_KeepsCarriageReturns()
    {
        FzfReadSettings settings = FzfReadSettings.FromOptions(new FzfOptions(), onWindows: false);

        Assert.IsFalse(settings.TrimsCarriageReturn);
    }

    [TestMethod]
    public void FromOptions_Read0OnWindows_EndsRecordsAtNulAndKeepsCarriageReturns()
    {
        FzfReadSettings settings = FzfReadSettings.FromOptions(new FzfOptions { Read0 = true }, onWindows: true);

        Assert.AreEqual((byte)0, settings.Delimiter);
        Assert.IsFalse(settings.TrimsCarriageReturn);
    }

    [TestMethod]
    public void FromOptions_Sync_HoldsUntilEnd()
    {
        FzfReadSettings settings = FzfReadSettings.FromOptions(new FzfOptions { Sync = true }, onWindows: false);

        Assert.IsTrue(settings.HoldsUntilEnd);
    }

    [TestMethod]
    public void FromOptions_ThisSystem_TrimsCarriageReturnsOnlyOnWindows()
    {
        FzfReadSettings settings = FzfReadSettings.FromOptions(new FzfOptions());

        Assert.AreEqual(OperatingSystem.IsWindows(), settings.TrimsCarriageReturn);
    }
}
