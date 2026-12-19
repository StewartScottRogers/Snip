using Snip.Eza.Render.Colours.Environment;
using static Snip.Eza.Render.UnitTests.Rendering.RenderingFixture;

namespace Snip.Eza.Render.UnitTests.Long.HeaderStyle;

/// <summary>
/// Pins <see cref="EntryListRenderer"/>'s long view header to the <c>hd</c> key of <c>EZA_COLORS</c>, <c>LS_COLORS</c> and
/// <c>reset</c>, as measured on eza 0.23.5 with <c>eza -ldh --color=always</c> (Windows x64, and Linux x86_64 under WSL).
/// </summary>
[TestClass]
public sealed class EntryListRendererHeaderStyleTests
{
    [TestMethod]
    public void Render_EzaColorsHd38Of5Of18_PaintsEachHeaderInIt()
    {
        string header = HeaderLine(ColourScheme.Create(null, "hd=38;5;18", null));

        Assert.AreEqual($"{E}[38;5;18mMode{E}[0m  {E}[38;5;18mSize{E}[0m {E}[38;5;18mDate Modified{E}[0m {E}[38;5;18mName{E}[0m", header);
    }

    [TestMethod]
    public void Render_DefaultColours_UnderlinesEachHeader()
    {
        string header = HeaderLine(DefaultColours());

        Assert.AreEqual($"{E}[4mMode{E}[0m  {E}[4mSize{E}[0m {E}[4mDate Modified{E}[0m {E}[4mName{E}[0m", header);
    }

    [TestMethod]
    public void Render_EzaColorsHd0_WritesTheHeadersBare()
    {
        string header = HeaderLine(ColourScheme.Create(null, "hd=0", null));

        Assert.AreEqual("Mode  Size Date Modified Name", header);
    }

    [TestMethod]
    public void Render_LsColorsHd_IsNotAnLsColorsKeySoTheHeadersStayUnderlined()
    {
        string header = HeaderLine(ColourScheme.Create("hd=32", null, null));

        Assert.AreEqual($"{E}[4mMode{E}[0m  {E}[4mSize{E}[0m {E}[4mDate Modified{E}[0m {E}[4mName{E}[0m", header);
    }

    [TestMethod]
    public void Render_ResetThenHd_KeepsTheHdStyle()
    {
        string header = HeaderLine(ColourScheme.Create(null, "reset:hd=32", null));

        Assert.AreEqual($"{E}[32mMode{E}[0m  {E}[32mSize{E}[0m {E}[32mDate Modified{E}[0m {E}[32mName{E}[0m", header);
    }

    [TestMethod]
    public void Render_ColourOff_WritesTheHeadersBare()
    {
        string output = Renderer(WindowsLong(colour: false) with { Header = true }).Render(Entries());

        Assert.AreEqual("Mode  Size Date Modified Name", output.Split('\n')[0]);
    }

    private static string HeaderLine(ColourScheme colours) =>
        Renderer(WindowsLong(colour: true) with { Header = true, Colours = colours }).Render(Entries()).Split('\n')[0];
}
