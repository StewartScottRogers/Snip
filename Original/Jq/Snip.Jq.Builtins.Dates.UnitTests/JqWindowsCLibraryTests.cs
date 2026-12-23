namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>The C runtime's time conversions, beyond what the builtins' tests reach.</summary>
[TestClass]
public sealed class JqWindowsCLibraryTests
{
    [TestMethod]
    public void Constructor_NullZone_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqWindowsCLibrary(null!));
    }

    [TestMethod]
    public void MakeUniversalAndFormatLocal_NullTime_Throw()
    {
        JqWindowsCLibrary conversions = new(FixedClock.Arizona);

        Assert.ThrowsExactly<ArgumentNullException>(() => conversions.MakeUniversal(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => conversions.FormatLocal(null!, "%Y"));
    }
}
