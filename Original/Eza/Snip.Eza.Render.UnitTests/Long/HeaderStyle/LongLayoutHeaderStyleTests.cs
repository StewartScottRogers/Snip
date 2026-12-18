using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Long;
using static Snip.Eza.Render.UnitTests.Long.LongFixture;

namespace Snip.Eza.Render.UnitTests.Long.HeaderStyle;

/// <summary>
/// Pins the long view's header to the theme's <c>hd</c> style, as measured on eza 0.23.5 (Windows x64, and Linux x86_64 under
/// WSL, which agree) with <c>eza -ldh --color=always a.txt</c> on a 3-byte <c>a.txt</c>.
/// </summary>
[TestClass]
public sealed class LongLayoutHeaderStyleTests
{
    private const string E = "\u001b";

    [TestMethod]
    public void Render_CustomHeaderStyle_PaintsEachHeaderInItLikeEzaColorsHd38Of5Of18()
    {
        string header = HeaderLine(new LongListing(WindowsColumns, Rows(), Header: true, UnderlineHeader: true, Windows: true)
        {
            HeaderStyle = SgrValueParser.Parse("38;5;18"),
        });

        Assert.AreEqual($"{E}[38;5;18mMode{E}[0m  {E}[38;5;18mSize{E}[0m {E}[38;5;18mDate Modified{E}[0m {E}[38;5;18mName{E}[0m", header);
    }

    [TestMethod]
    public void Render_HeaderStyleWithAttributesAndColours_WritesAttributesThenBackgroundThenForegroundLikeHd4Of41Of33()
    {
        string header = HeaderLine(new LongListing(WindowsColumns, Rows(), Header: true, UnderlineHeader: true, Windows: true)
        {
            HeaderStyle = SgrValueParser.Parse("4;41;33"),
        });

        Assert.AreEqual($"{E}[4;41;33mMode{E}[0m  {E}[4;41;33mSize{E}[0m {E}[4;41;33mDate Modified{E}[0m {E}[4;41;33mName{E}[0m", header);
    }

    [TestMethod]
    public void Render_NoHeaderStyleGiven_UnderlinesEachHeaderAsEzasDefaultHd()
    {
        string header = HeaderLine(new LongListing(WindowsColumns, Rows(), Header: true, UnderlineHeader: true, Windows: true));

        Assert.AreEqual($"{E}[4mMode{E}[0m  {E}[4mSize{E}[0m {E}[4mDate Modified{E}[0m {E}[4mName{E}[0m", header);
    }

    [TestMethod]
    public void Render_PlainHeaderStyle_WritesTheHeadersBareLikeHd0()
    {
        string header = HeaderLine(new LongListing(WindowsColumns, Rows(), Header: true, UnderlineHeader: true, Windows: true)
        {
            HeaderStyle = SgrValueParser.Parse("0"),
        });

        Assert.AreEqual("Mode  Size Date Modified Name", header);
    }

    [TestMethod]
    public void Render_ColourOff_IgnoresTheHeaderStyleLikeColorNever()
    {
        string header = HeaderLine(new LongListing(WindowsColumns, Rows(), Header: true, UnderlineHeader: false, Windows: true)
        {
            HeaderStyle = new AnsiStyle(AnsiAttributes.None, Foreground: "32"),
        });

        Assert.AreEqual("Mode  Size Date Modified Name", header);
    }

    private static LongRow[] Rows() => [Row("-a---", "3", "18 Dec 13:42", "a.txt")];

    private static string HeaderLine(LongListing listing) => LongLayout.Render(listing).Split('\n')[0];
}
