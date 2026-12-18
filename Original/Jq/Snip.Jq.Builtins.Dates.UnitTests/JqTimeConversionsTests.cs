namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>The C runtime's time conversions, beyond what the builtins' tests reach.</summary>
[TestClass]
public sealed class JqTimeConversionsTests
{
    [TestMethod]
    public void Constructor_NullZone_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqTimeConversions(null!));
    }

    [TestMethod]
    public void MakeUniversalAndTryNormaliseLocal_NullTime_Throw()
    {
        JqTimeConversions conversions = new(FixedClock.Arizona);

        Assert.ThrowsExactly<ArgumentNullException>(() => JqTimeConversions.MakeUniversal(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => conversions.TryNormaliseLocal(null!));
    }
}
