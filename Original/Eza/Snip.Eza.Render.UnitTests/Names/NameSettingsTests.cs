using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

[TestClass]
public sealed class NameSettingsTests
{
    [TestMethod]
    public void Default_IsEzaWithNoNameOption()
    {
        Assert.AreEqual(new NameSettings(false, 1, false, true, false, AbsoluteMode.Off), NameSettings.Default);
    }
}
