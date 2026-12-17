using Snip.Bat.Decorations.Style;

namespace Snip.Bat.Decorations.Tests.Style;

/// <summary>Pins WrappingModeResolver to bat 0.27.0's measured --wrap and -S.</summary>
[TestClass]
public sealed class WrappingModeResolverTests
{
    [TestMethod]
    [DataRow("auto", false, WrappingMode.Character)]
    [DataRow("character", false, WrappingMode.Character)]
    [DataRow("never", false, WrappingMode.Never)]
    [DataRow("word", false, WrappingMode.Word)]
    [DataRow("character", true, WrappingMode.Never)]
    public void Resolve_WrapAndChop_MatchesBat(string wrap, bool chopLongLines, WrappingMode expected)
    {
        Assert.AreEqual(expected, WrappingModeResolver.Resolve(wrap, chopLongLines));
    }

    [TestMethod]
    public void Resolve_NullWrap_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => WrappingModeResolver.Resolve(null!, false));
    }
}
