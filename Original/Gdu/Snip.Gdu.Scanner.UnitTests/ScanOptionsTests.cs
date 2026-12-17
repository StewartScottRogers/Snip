namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class ScanOptionsTests
{
    [TestMethod]
    public void EffectiveCores_OutsideOneToProcessorCount_IsTheProcessorCount()
    {
        Assert.AreEqual(3, new ScanOptions { MaxCores = 3 }.EffectiveCores(8));
        Assert.AreEqual(8, new ScanOptions { MaxCores = 99 }.EffectiveCores(8));
        Assert.AreEqual(8, new ScanOptions { MaxCores = 0 }.EffectiveCores(8));
        Assert.AreEqual(Environment.ProcessorCount, new ScanOptions().MaxCores);
    }
}
