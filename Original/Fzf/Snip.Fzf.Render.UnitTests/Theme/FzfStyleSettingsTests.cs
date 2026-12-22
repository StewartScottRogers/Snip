using static Snip.Fzf.Render.Theme.FzfStylesMeasured;

namespace Snip.Fzf.Render.Theme;

/// <summary><see cref="FzfStyleSettings"/> reads <c>--bold</c>, <c>--black</c> and their <c>--no-</c> forms from the options.</summary>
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
    [DataRow(new[] { "--bold" }, true)]
    [DataRow(new[] { "--no-bold", "--bold" }, true)]
    [DataRow(new[] { "--bold", "--no-bold" }, false)]
    [DataRow(new[] { "--no-bold", "--color=bw" }, false)]
    public void From_BoldForms_TheLastWins(string[] arguments, bool expected) =>
        Assert.AreEqual(expected, FzfStyleSettings.From(OptionsOf(arguments)).Bold);

    [TestMethod]
    [DataRow(new[] { "--black" }, true)]
    [DataRow(new[] { "--no-black" }, false)]
    [DataRow(new[] { "--no-black", "--black" }, true)]
    [DataRow(new[] { "--black", "--no-black" }, false)]
    public void From_BlackForms_TheLastWins(string[] arguments, bool expected) =>
        Assert.AreEqual(expected, FzfStyleSettings.From(OptionsOf(arguments)).Black);

    [TestMethod]
    public void From_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfStyleSettings.From(null!));
    }
}
