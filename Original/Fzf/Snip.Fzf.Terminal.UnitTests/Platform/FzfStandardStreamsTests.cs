using Snip.Fzf.Terminal.Platform;

namespace Snip.Fzf.Terminal.UnitTests.Platform;

[TestClass]
public sealed class FzfStandardStreamsTests
{
    [TestMethod]
    public void OpenOutputAndError_OpenStreamsThatOnlyWrite()
    {
        using Stream output = FzfStandardStreams.OpenOutput();
        using Stream error = FzfStandardStreams.OpenError();

        Assert.IsTrue(output.CanWrite);
        Assert.IsFalse(output.CanRead);
        Assert.IsTrue(error.CanWrite);
        Assert.IsFalse(error.CanRead);
    }
}
