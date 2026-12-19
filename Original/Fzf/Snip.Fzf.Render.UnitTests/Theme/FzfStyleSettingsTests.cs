using static Snip.Fzf.Render.Theme.FzfStylesMeasured;

namespace Snip.Fzf.Render.Theme;

/// <summary><see cref="FzfStyleSettings"/> reads <c>--no-bold</c> from the options.</summary>
[TestClass]
public sealed class FzfStyleSettingsTests
{
    [TestMethod]
    public void From_NoOptions_IsTheDefault()
    {
        FzfStyleSettings settings = FzfStyleSettings.From(OptionsOf());

        Assert.AreEqual(FzfStyleSettings.Default, settings);
        Assert.IsTrue(settings.Bold);
        Assert.IsFalse(settings.Black);
    }

    [TestMethod]
    public void From_NoBold_TurnsBoldOff()
    {
        FzfStyleSettings settings = FzfStyleSettings.From(OptionsOf("--no-bold"));

        Assert.IsFalse(settings.Bold);
    }

    [TestMethod]
    public void From_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfStyleSettings.From(null!));
    }
}
