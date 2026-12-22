using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Theme;

namespace Snip.Fzf.Render.Sections;

/// <summary><see cref="FzfSectionBorderSettings.From"/>: each section's label and the character set.</summary>
[TestClass]
public sealed class FzfSectionBorderSettingsTests
{
    [TestMethod]
    public void From_NoOptions_GivesTheDefaults() =>
        Assert.AreEqual(FzfSectionBorderSettings.Default, FzfSectionBorderSettings.From(FzfStylesMeasured.OptionsOf()));

    [TestMethod]
    public void From_LabelsAndPositions_GivesEachSectionItsOwn()
    {
        FzfSectionBorderSettings settings = FzfSectionBorderSettings.From(FzfStylesMeasured.OptionsOf(
            "--no-unicode", "--input-label=I", "--header-label=H", "--header-label-pos=3", "--footer-label=F", "--footer-label-pos=-2:bottom"));

        FzfSectionBorderSettings expected = new()
        {
            Unicode = false,
            InputLabel = new FzfSectionLabel("I", FzfLabelPosition.Center),
            HeaderLabel = new FzfSectionLabel("H", new FzfLabelPosition(3, false)),
            FooterLabel = new FzfSectionLabel("F", new FzfLabelPosition(-2, true)),
        };
        Assert.AreEqual(expected, settings);
    }
}
