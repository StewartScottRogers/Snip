using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Rendering;
using static Snip.Eza.Render.UnitTests.Rendering.RenderingFixture;

namespace Snip.Eza.Render.UnitTests.Rendering;

/// <summary>Pins <see cref="PermissionsCell"/>'s per-character styles.</summary>
[TestClass]
public sealed class PermissionsCellTests
{
    private static readonly EzaTheme Theme = EzaTheme.CreateDefault();

    [TestMethod]
    public void WindowsSpans_HiddenSystem_MatchesEzaMeasuredBytes()
    {
        string cell = PaintedSpans.Join(PermissionsCell.WindowsSpans(EntryKind.File, "-a-hs", Theme)).Text;

        Assert.AreEqual($"{E}[1;90m-{E}[0ma{E}[1;90m-{E}[0m{E}[35mhs{E}[0m", cell);
    }

    [TestMethod]
    public void WindowsSpans_ReadOnly_MatchesEzaMeasuredBytes()
    {
        string cell = PaintedSpans.Join(PermissionsCell.WindowsSpans(EntryKind.File, "-ar--", Theme)).Text;

        Assert.AreEqual($"{E}[1;90m-{E}[0ma{E}[1;33mr{E}[90m--{E}[0m", cell);
    }

    [TestMethod]
    public void WindowsSpans_Directory_PaintsTheKindInTheDirectoryStyle()
    {
        string cell = PaintedSpans.Join(PermissionsCell.WindowsSpans(EntryKind.Directory, "d----", Theme)).Text;

        Assert.AreEqual(DirectoryMode, cell);
    }

    [TestMethod]
    [DataRow(EntryKind.File, ".rwxr-xr--", ".\u001b[1;33mr\u001b[31mw\u001b[4;32mx\u001b[0m\u001b[33mr\u001b[1;90m-\u001b[0m\u001b[32mx\u001b[33mr\u001b[1;90m--\u001b[0m")]
    [DataRow(EntryKind.Directory, "drwxrwxrwt", "\u001b[1;34md\u001b[33mr\u001b[31mw\u001b[32mx\u001b[0m\u001b[33mr\u001b[31mw\u001b[32mx\u001b[33mr\u001b[31mw\u001b[35mt\u001b[0m")]
    [DataRow(EntryKind.File, ".rwsr-sr-x", ".\u001b[1;33mr\u001b[31mw\u001b[0m\u001b[35ms\u001b[33mr\u001b[1;90m-\u001b[0m\u001b[35ms\u001b[33mr\u001b[1;90m-\u001b[0m\u001b[32mx\u001b[0m")]
    [DataRow(EntryKind.CharacterDevice, "crw-rw-rw-", "\u001b[1;33mcr\u001b[31mw\u001b[90m-\u001b[0m\u001b[33mr\u001b[31mw\u001b[1;90m-\u001b[0m\u001b[33mr\u001b[31mw\u001b[1;90m-\u001b[0m")]
    [DataRow(EntryKind.Pipe, "|rw-r--r--", "\u001b[33m|\u001b[1mr\u001b[31mw\u001b[90m-\u001b[0m\u001b[33mr\u001b[1;90m--\u001b[0m\u001b[33mr\u001b[1;90m--\u001b[0m")]
    public void UnixSpans_DefaultTheme_MatchesEzaLinuxMeasuredBytes(EntryKind kind, string permissions, string expected)
    {
        string cell = PaintedSpans.Join(PermissionsCell.UnixSpans(kind, permissions, Theme)).Text;

        Assert.AreEqual(expected, cell);
    }

    [TestMethod]
    [DataRow(EntryKind.File, ".rwSrwSrwT", ".\u001b[1;33mr\u001b[31mw\u001b[0m\u001b[38;5;12mS\u001b[33mr\u001b[31mw\u001b[38;5;12mS\u001b[33mr\u001b[31mw\u001b[38;5;12mT\u001b[0m")]
    [DataRow(EntryKind.Directory, "drwsrwsrwt", "\u001b[1;34md\u001b[33mr\u001b[31mw\u001b[0m\u001b[38;5;12ms\u001b[33mr\u001b[31mw\u001b[38;5;12ms\u001b[33mr\u001b[31mw\u001b[38;5;12mt\u001b[0m")]
    public void UnixSpans_SpecialBitsApartFromAFilesUserS_UseSf(EntryKind kind, string permissions, string expected)
    {
        EzaTheme theme = EzaTheme.CreateDefault();
        theme["su"] = new AnsiStyle(AnsiAttributes.None, "38;5;11");
        theme["sf"] = new AnsiStyle(AnsiAttributes.None, "38;5;12");

        string cell = PaintedSpans.Join(PermissionsCell.UnixSpans(kind, permissions, theme)).Text;

        Assert.AreEqual(expected, cell);
    }
}
