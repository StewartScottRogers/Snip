using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Environment;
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

    // As eza 0.23.5 printed them: a link to a file, broken or not; a junction or a link to a directory, broken or not; then
    // a hidden system junction and a read-only hidden system link to a file.
    [TestMethod]
    [DataRow("la---", "\u001b[33ml\u001b[0ma\u001b[1;90m---\u001b[0m")]
    [DataRow("l----", "\u001b[33ml\u001b[1;90m----\u001b[0m")]
    [DataRow("la-hs", "\u001b[33ml\u001b[0ma\u001b[1;90m-\u001b[0m\u001b[35mhs\u001b[0m")]
    [DataRow("larhs", "\u001b[33ml\u001b[0ma\u001b[1;33mr\u001b[0m\u001b[35mhs\u001b[0m")]
    public void WindowsSpans_Link_MatchesEzaMeasuredBytes(string attributes, string expected)
    {
        string cell = PaintedSpans.Join(PermissionsCell.WindowsSpans(EntryKind.Symlink, attributes, Theme)).Text;

        Assert.AreEqual(expected, cell);
    }

    [TestMethod]
    [DataRow("ln=35", null, "la---", "\u001b[33ml\u001b[0ma\u001b[1;90m---\u001b[0m")]
    [DataRow(null, "ln=35", "la---", "\u001b[33ml\u001b[0ma\u001b[1;90m---\u001b[0m")]
    [DataRow("ln=35", null, "l----", "\u001b[33ml\u001b[1;90m----\u001b[0m")]
    [DataRow(null, "ln=35", "l----", "\u001b[33ml\u001b[1;90m----\u001b[0m")]
    [DataRow("pi=35", null, "l----", "\u001b[35ml\u001b[1;90m----\u001b[0m")]
    [DataRow(null, "pi=35", "l----", "\u001b[35ml\u001b[1;90m----\u001b[0m")]
    [DataRow("fi=35", null, "larhs", "\u001b[33ml\u001b[35ma\u001b[1;33mr\u001b[0m\u001b[35mhs\u001b[0m")]
    [DataRow(null, "fi=35", "larhs", "\u001b[33ml\u001b[35ma\u001b[1;33mr\u001b[0m\u001b[35mhs\u001b[0m")]
    public void WindowsSpans_LinkWithColourVariables_TakesPiForItsKindAndFiForArchiveButNeverLn(string? lsColors, string? ezaColors, string attributes, string expected)
    {
        EzaTheme theme = ColourScheme.Create(lsColors, ezaColors, null).Theme;

        string cell = PaintedSpans.Join(PermissionsCell.WindowsSpans(EntryKind.Symlink, attributes, theme)).Text;

        Assert.AreEqual(expected, cell);
    }

    [TestMethod]
    [DataRow(null, null, "\u001b[36ml\u001b[0m")]
    [DataRow("ln=35", null, "\u001b[35ml\u001b[0m")]
    [DataRow(null, "ln=35", "\u001b[35ml\u001b[0m")]
    [DataRow("pi=35", null, "\u001b[36ml\u001b[0m")]
    public void UnixSpans_Link_PaintsTheKindInTheLinkStyle(string? lsColors, string? ezaColors, string expected)
    {
        EzaTheme theme = ColourScheme.Create(lsColors, ezaColors, null).Theme;

        string kind = PaintedSpans.Join(PermissionsCell.UnixSpans(EntryKind.Symlink, "lrwxrwxrwx", theme)[..1]).Text;

        Assert.AreEqual(expected, kind);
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
