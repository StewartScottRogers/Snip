using Snip.SideEffects;

namespace Snip.TerminalDevices;

[TestClass]
public sealed class SystemTerminalDeviceTests
{
    [TestMethod]
    public void Open_WhereTheTerminalIsRefused_Throws()
    {
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(SystemTerminalDevice.Open);
    }

    [TestMethod]
    public void TputColours_WhereProgramsAreRefused_SaysNothingWithoutARefusal()
    {
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.IsNull(SystemTerminalDevice.TputColours());
        Assert.IsNull(scope.FirstRefusal);
    }
}
