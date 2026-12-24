namespace Snip.Mcp;

[TestClass]
public sealed class FreeMemoryTests
{
    [TestMethod]
    public void Measure_OnThisComputer_IsNeverMoreThanTheRuntimeMayUse()
    {
        long free = FreeMemory.Measure();

        Assert.IsGreaterThanOrEqualTo(0, free);
        Assert.IsLessThanOrEqualTo(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes, free);
    }
}
