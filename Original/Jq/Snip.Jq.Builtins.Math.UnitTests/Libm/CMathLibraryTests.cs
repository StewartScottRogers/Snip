using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.UnitTests.Libm;

/// <summary>
/// <see cref="CMathLibrary"/>: the C library chosen for each operating system. Choosing one does not load it.
/// </summary>
[TestClass]
public sealed class CMathLibraryTests
{
    [TestMethod]
    public void For_Windows_IsTheUniversalCRuntime()
    {
        CMathLibrary library = CMathLibrary.For(isWindows: true, isMacOS: false);

        Assert.AreSame(WindowsCMath.Functions, library);
    }

    [TestMethod]
    public void For_MacOS_IsLibSystem()
    {
        CMathLibrary library = CMathLibrary.For(isWindows: false, isMacOS: true);

        Assert.AreSame(MacOSCMath.Functions, library);
    }

    [TestMethod]
    public void For_AnythingElse_IsGlibc()
    {
        CMathLibrary library = CMathLibrary.For(isWindows: false, isMacOS: false);

        Assert.AreSame(LinuxCMath.Functions, library);
    }

    [TestMethod]
    public void Current_RunningOperatingSystem_IsItsLibrary()
    {
        CMathLibrary expected = CMathLibrary.For(OperatingSystem.IsWindows(), OperatingSystem.IsMacOS());

        Assert.AreSame(expected, CMathLibrary.Current);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Exp10_Windows_IsTenToThePowerFromPow()
    {
        double actual = WindowsCMath.Functions.Exp10(3);

        Assert.AreEqual(1000.0, actual);
    }
}
