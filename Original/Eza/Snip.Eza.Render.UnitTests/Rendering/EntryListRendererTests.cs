using Snip.Eza.Metadata;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;
using static Snip.Eza.Render.UnitTests.Rendering.RenderingFixture;

namespace Snip.Eza.Render.UnitTests.Rendering;

/// <summary>Pins <see cref="EntryListRenderer"/> to the bytes eza 0.23.5 printed for the fixture (Windows, measured).</summary>
[TestClass]
public sealed class EntryListRendererTests
{
    private const string Five = E + "[32m5" + E + "[0m";
    private const string TwoK = E + "[1;32m2.0k" + E + "[0m";
    private const string NoSize = E + "[1;90m-" + E + "[0m";
    private const string March = E + "[34m 5 Mar  2024" + E + "[0m";
    private const string December = E + "[34m 1 Dec 09:30" + E + "[0m";
    private const string November = E + "[34m20 Nov 14:00" + E + "[0m";
    private const string Big = E + "[1;33mbig.rs" + E + "[0m";
    private const string Sub = E + "[1;34msub" + E + "[0m";

    [TestMethod]
    public void Render_LongColoured_MatchesEzaLd()
    {
        EntryListRenderer renderer = Renderer(WindowsLong(colour: true));

        string output = renderer.Render(Entries());

        Assert.AreEqual(
            $"{ArchiveFile}    {Five} {March} a.txt\n{ArchiveFile} {TwoK} {December} {Big}\n{DirectoryMode}    {NoSize} {November} {Sub}\n",
            output);
    }

    [TestMethod]
    public void Render_LongHeaderBytesColoured_MatchesEzaLdhB()
    {
        EntryListRenderer renderer = Renderer(WindowsLong(colour: true) with { Header = true, SizeFormat = SizeFormat.Bytes });

        string output = renderer.Render(Entries());

        string header = $"{E}[4mMode{E}[0m   {E}[4mSize{E}[0m {E}[4mDate Modified{E}[0m {E}[4mName{E}[0m\n";
        string twoThousand = E + "[1;32m2,048" + E + "[0m";
        Assert.AreEqual(
            $"{header}{ArchiveFile}     {Five} {March}  a.txt\n{ArchiveFile} {twoThousand} {December}  {Big}\n{DirectoryMode}     {NoSize} {November}  {Sub}\n",
            output);
    }

    [TestMethod]
    public void Render_LongHeaderUncoloured_MatchesEzaLdhColorNever()
    {
        EntryListRenderer renderer = Renderer(WindowsLong(colour: false) with { Header = true });

        string output = renderer.Render(Entries());

        Assert.AreEqual(
            "Mode  Size Date Modified Name\n-a---    5  5 Mar  2024  a.txt\n-a--- 2.0k  1 Dec 09:30  big.rs\nd----    - 20 Nov 14:00  sub\n",
            output);
    }

    [TestMethod]
    public void Render_LongWithFlags_MatchesEzaLdO()
    {
        RenderSettings settings = WindowsLong(colour: true) with { Columns = [LongColumn.Permissions, LongColumn.Size, LongColumn.Flags, LongColumn.Modified] };

        string output = Renderer(settings).Render(Entries());

        Assert.AreEqual(
            $"{ArchiveFile}    {Five} archive {March} a.txt\n{ArchiveFile} {TwoK} archive {December} {Big}\n{DirectoryMode}    {NoSize} -       {November} {Sub}\n",
            output);
    }

    [TestMethod]
    public void Render_LongWithEveryColumnSuppressed_MatchesEzaLdNoColumns()
    {
        RenderSettings settings = WindowsLong(colour: true) with { Columns = [] };

        string output = Renderer(settings).Render(Entries());

        Assert.AreEqual($"a.txt\n{Big}\n{Sub}\n", output);
    }

    [TestMethod]
    public void Render_LongGridWithWidth_MatchesEzaLdGWidth80()
    {
        RenderSettings settings = WindowsLong(colour: true) with { LongGrid = true, Width = 80 };

        string output = Renderer(settings).Render(Entries());

        Assert.AreEqual(
            $"{ArchiveFile}    {Five} {March}  a.txt     {DirectoryMode}    {NoSize} {November}  {Sub}\n{ArchiveFile} {TwoK} {December}  {Big}\n",
            output);
    }

    [TestMethod]
    public void Render_GridWithIconsAndClassify_MatchesEzaDFIconsWidth30()
    {
        RenderSettings settings = new(EntryLayout.Grid, NameSettings.Default with { ShowIcons = true, Classify = true })
        {
            Colours = DefaultColours(),
            Width = 30,
        };

        string output = Renderer(settings).Render(Entries());

        Assert.AreEqual($"\uF15C a.txt  {E}[33m\uE68B {E}[1mbig.rs{E}[0m  {E}[34m\uE5FF {E}[1msub{E}[0m/\n", output);
    }

    [TestMethod]
    public void Render_GridAcross_MatchesEzaDxWidth20()
    {
        RenderSettings settings = new(EntryLayout.Grid, NameSettings.Default)
        {
            Colours = DefaultColours(),
            Direction = GridDirection.Across,
            Width = 20,
        };

        string output = Renderer(settings).Render(Entries());

        Assert.AreEqual($"a.txt  {Big}\n{Sub}\n", output);
    }

    [TestMethod]
    public void Render_OneLineWithClassify_MatchesEzaD1ClassifyAlways()
    {
        RenderSettings settings = new(EntryLayout.OneLine, NameSettings.Default with { Classify = true })
        {
            Colours = DefaultColours(),
            Width = 80,
        };

        string output = Renderer(settings).Render(Entries());

        Assert.AreEqual($"a.txt\n{Big}\n{Sub}/\n", output);
    }

    [TestMethod]
    public void Render_OneLineWithIconsAndHyperlinks_MatchesEzaD1IconsHyperlink()
    {
        RenderSettings settings = new(EntryLayout.OneLine, NameSettings.Default with { ShowIcons = true, Hyperlink = true }) { Colours = DefaultColours() };

        string output = Renderer(settings).Render(Entries());

        string Open(string name) => E + @"]8;;file://C:\fx\" + name + E + "\\";
        Assert.AreEqual(
            $"\uF15C {Open("a.txt")}a.txt{LinkClose}\n{E}[33m\uE68B {E}[0m{Open("big.rs")}{Big}{LinkClose}\n{E}[34m\uE5FF {E}[0m{Open("sub")}{Sub}{LinkClose}\n",
            output);
    }

    [TestMethod]
    public void Render_GridWithoutWidth_PrintsOneNamePerLine()
    {
        RenderSettings settings = new(EntryLayout.Grid, NameSettings.Default);

        string output = Renderer(settings).Render(Entries());

        Assert.AreEqual("a.txt\nbig.rs\nsub\n", output);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new EntryListRenderer(null!, TimeProvider.System));
        Assert.ThrowsExactly<ArgumentNullException>(() => new EntryListRenderer(new RenderSettings(EntryLayout.Grid, NameSettings.Default), null!));
    }

    [TestMethod]
    public void Render_NullEntries_Throws()
    {
        EntryListRenderer renderer = Renderer(new RenderSettings(EntryLayout.Grid, NameSettings.Default));

        Assert.ThrowsExactly<ArgumentNullException>(() => renderer.Render(null!));
    }
}
