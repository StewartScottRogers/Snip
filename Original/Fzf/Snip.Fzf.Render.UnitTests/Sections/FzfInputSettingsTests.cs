using Snip.Fzf.Render.Theme;

namespace Snip.Fzf.Render.Sections;

/// <summary><see cref="FzfInputSettings.From"/>: the prompt and ghost text.</summary>
[TestClass]
public sealed class FzfInputSettingsTests
{
    [TestMethod]
    public void From_NoOptions_GivesTheDefaults() =>
        Assert.AreEqual(FzfInputSettings.Default, FzfInputSettings.From(FzfStylesMeasured.OptionsOf()));

    [TestMethod]
    public void From_PromptAndGhost_TakesThem() =>
        Assert.AreEqual(
            new FzfInputSettings { Prompt = "p: ", Ghost = "g" },
            FzfInputSettings.From(FzfStylesMeasured.OptionsOf("--prompt=p: ", "--ghost=g")));
}
