using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

/// <summary>Pins <c>--short-nix</c> to what eza 0.23.5 was measured to print.</summary>
[TestClass]
public sealed class NixStoreNameTests
{
    private const string E = "\u001b";
    private const string Hash = "3n4gpgvpwz0h7wcj8m2k5s1b9d6f0a4q";
    private const string HashStyle = E + "[1;90m";
    private const string NameStyle = E + "[36m";
    private static readonly NameSettings ShortNix = NameSettings.Default with { ShortNix = true };

    [TestMethod]
    [DataRow(Hash + "-hello-1.0", "3n4gpgvp…-hello-1.0")]
    [DataRow("/nix/store/" + Hash + "-a/bin/" + Hash + "-b", "/nix/store/3n4gpgvp…-a/bin/3n4gpgvp…-b")]
    [DataRow(Hash, Hash)]
    [DataRow(Hash + ".drv", Hash + ".drv")]
    [DataRow("x" + Hash + "-a", "x" + Hash + "-a")]
    [DataRow("dir\\" + Hash + "-a", "dir\\" + Hash + "-a")]
    [DataRow("3n4gpgvpwz0h7wcj8m2k5s1b9d6f0a4e-a", "3n4gpgvpwz0h7wcj8m2k5s1b9d6f0a4e-a")]
    [DataRow("3N4gpgvpwz0h7wcj8m2k5s1b9d6f0a4q-a", "3N4gpgvpwz0h7wcj8m2k5s1b9d6f0a4q-a")]
    [DataRow("", "")]
    public void Shorten_Text_AbbreviatesHashesAtTheStartOfAComponent(string text, string expected) =>
        Assert.AreEqual(expected, NixStoreName.Shorten(text));

    [TestMethod]
    public void Render_ShortNix_QuotesEachPartByItself() =>
        Assert.AreEqual(new GridCell("3n4gpgvp…'-d ir'", 16), NameCell.Render(File(Hash + "-d ir"), ShortNix, AnsiStyle.Plain));

    [TestMethod]
    [DataRow(false, HashStyle + "3n4gpgvp…" + E + "[0m" + NameStyle + "-x" + E + "[0m")]
    [DataRow(true, E + "]8;;file:///t/" + Hash + "-x" + E + "\\" + HashStyle + "3n4gpgvp…" + E + "[0m" + NameStyle + "-x" + E + "[0m" + E + "]8;;" + E + "\\")]
    public void Render_ShortNixColoured_PaintsTheHashApartAndLinksTheWholeName(bool hyperlink, string expected)
    {
        AnsiStyle nameStyle = new(AnsiAttributes.None, "36");

        GridCell cell = NameCell.Render(File(Hash + "-x"), ShortNix with { Hyperlink = hyperlink }, nameStyle, EzaTheme.CreateDefault()["xx"]);

        Assert.AreEqual(expected, cell.Text);
        Assert.AreEqual(11, cell.DisplayWidth);
    }

    private static EntryName File(string name) => new(name, EntryKind.File, "/t/" + name, "/t/" + name);
}
