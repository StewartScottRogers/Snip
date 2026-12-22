using Snip.Fzf.Options.Typed.Info;
using Snip.Fzf.Render.Theme;

namespace Snip.Fzf.Render.Sections;

/// <summary><see cref="FzfInfoSettings.From"/>: the last of each option wins, as fzf 0.76.0's <c>src/options.go</c> reads them.</summary>
[TestClass]
public sealed class FzfInfoSettingsTests
{
    [TestMethod]
    [DataRow("", "⠋⠙⠹⠸⠼⠴⠦⠧⠇⠏")]
    [DataRow("--no-unicode", @"-\|/-\|/")]
    [DataRow("--no-unicode --unicode", "⠋⠙⠹⠸⠼⠴⠦⠧⠇⠏")]
    [DataRow("--spinner=ab", "ab")]
    [DataRow("--spinner=ab --no-spinner", "")]
    [DataRow("--no-spinner --spinner=語a", "語a ")]
    public void From_Spinner_GivesItsFrames(string arguments, string expectedFrames) =>
        Assert.AreEqual(expectedFrames, string.Concat(SettingsOf(arguments).SpinnerFrames));

    [TestMethod]
    [DataRow("", "─")]
    [DataRow("--no-unicode", "-")]
    [DataRow("--separator==", "=")]
    [DataRow("--separator== --no-separator", "")]
    [DataRow("--style=minimal", "")]
    [DataRow("--separator== --style=full", "─")]
    [DataRow("--style=minimal --separator==", "=")]
    public void From_Separator_GivesItsText(string arguments, string expected) =>
        Assert.AreEqual(expected, SettingsOf(arguments).Separator);

    [TestMethod]
    public void From_Info_GivesItsStyle() =>
        Assert.AreEqual(new FzfInfoStyle(FzfInfoPlacement.Inline, "[P]"), SettingsOf("--info=inline:[P]").Style);

    private static FzfInfoSettings SettingsOf(string arguments) =>
        FzfInfoSettings.From(FzfStylesMeasured.OptionsOf(arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries)));
}
