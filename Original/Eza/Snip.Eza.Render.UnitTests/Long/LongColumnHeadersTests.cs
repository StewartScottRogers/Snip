using Snip.Eza.Render.Long;

namespace Snip.Eza.Render.UnitTests.Long;

/// <summary>Pins <see cref="LongColumnHeaders"/> to the headers and alignment eza 0.23.5 printed.</summary>
[TestClass]
public sealed class LongColumnHeadersTests
{
    [TestMethod]
    public void Header_PermissionsOnWindows_IsMode()
    {
        Assert.AreEqual("Mode", LongColumnHeaders.Header(LongColumn.Permissions, windows: true));
        Assert.AreEqual("Permissions", LongColumnHeaders.Header(LongColumn.Permissions, windows: false));
    }

    [TestMethod]
    public void Header_OtherColumnOnWindows_IsTheSameAsOnUnix()
    {
        Assert.AreEqual("Date Accessed", LongColumnHeaders.Header(LongColumn.Accessed, windows: true));
        Assert.AreEqual("Security Context", LongColumnHeaders.Header(LongColumn.SecurityContext, windows: false));
    }

    [TestMethod]
    public void Header_CodeColumns_AreAsMeasured()
    {
        LongColumn[] columns = [LongColumn.Language, LongColumn.CodeLines, LongColumn.CodePercent];

        CollectionAssert.AreEqual(
            new[] { "Language", "Code", "Code %" },
            columns.Select(column => LongColumnHeaders.Header(column, windows: true)).ToArray());
    }

    [TestMethod]
    public void IsRightAligned_NumbersAndGit_AreRightAligned()
    {
        LongColumn[] right = [.. Enum.GetValues<LongColumn>().Where(LongColumnHeaders.IsRightAligned)];

        CollectionAssert.AreEqual(new[] { LongColumn.Inode, LongColumn.Links, LongColumn.Size, LongColumn.CodeLines, LongColumn.CodePercent, LongColumn.Blocks, LongColumn.Git }, right);
    }
}
