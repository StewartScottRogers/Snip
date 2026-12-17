namespace Snip.Eza.Metadata.UnitTests;

[TestClass]
public sealed class PermissionsFormatterTests
{
    [TestMethod]
    [DataRow(EntryKind.File, 420, ".rw-r--r--")]
    [DataRow(EntryKind.File, 493, ".rwxr-xr-x")]
    [DataRow(EntryKind.File, 2541, ".rwsr-xr-x")]
    [DataRow(EntryKind.File, 1444, ".rw-r-Sr--")]
    [DataRow(EntryKind.File, 3492, ".rwSr-Sr--")]
    [DataRow(EntryKind.File, 0, ".---------")]
    [DataRow(EntryKind.Directory, 493, "drwxr-xr-x")]
    [DataRow(EntryKind.Directory, 1023, "drwxrwxrwt")]
    [DataRow(EntryKind.Directory, 1016, "drwxrwx--T")]
    [DataRow(EntryKind.Symlink, 511, "lrwxrwxrwx")]
    [DataRow(EntryKind.Pipe, 420, "|rw-r--r--")]
    [DataRow(EntryKind.Socket, 493, "srwxr-xr-x")]
    [DataRow(EntryKind.CharacterDevice, 438, "crw-rw-rw-")]
    [DataRow(EntryKind.BlockDevice, 432, "brw-rw----")]
    public void FormatUnix_OnLinux_MatchesEza(EntryKind kind, int mode, string expected)
    {
        string text = PermissionsFormatter.FormatUnix(kind, (UnixFileMode)mode);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    [DataRow(420, "0644")]
    [DataRow(493, "0755")]
    [DataRow(2541, "4755")]
    [DataRow(1444, "2644")]
    [DataRow(1023, "1777")]
    [DataRow(3492, "6644")]
    [DataRow(0, "0000")]
    public void FormatOctal_OnLinux_MatchesEza(int mode, string expected)
    {
        string text = PermissionsFormatter.FormatOctal((UnixFileMode)mode);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    [DataRow(EntryKind.File, FileAttributes.Archive, "-a---")]
    [DataRow(EntryKind.File, FileAttributes.Normal, "-----")]
    [DataRow(EntryKind.File, FileAttributes.ReadOnly | FileAttributes.Archive, "-ar--")]
    [DataRow(EntryKind.File, FileAttributes.Hidden | FileAttributes.Archive, "-a-h-")]
    [DataRow(EntryKind.File, FileAttributes.System | FileAttributes.Archive, "-a--s")]
    [DataRow(EntryKind.File, FileAttributes.ReadOnly | FileAttributes.Hidden | FileAttributes.System | FileAttributes.Archive, "-arhs")]
    [DataRow(EntryKind.Directory, FileAttributes.Directory, "d----")]
    [DataRow(EntryKind.Directory, FileAttributes.Directory | FileAttributes.Hidden, "d--h-")]
    [DataRow(EntryKind.Symlink, FileAttributes.ReparsePoint | FileAttributes.Archive, "la---")]
    public void FormatAttributes_OnWindows_MatchesEza(EntryKind kind, FileAttributes attributes, string expected)
    {
        string text = PermissionsFormatter.FormatAttributes(kind, attributes);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    [DataRow(FileAttributes.Archive, "archive")]
    [DataRow(FileAttributes.Normal, "-")]
    [DataRow(FileAttributes.Directory, "-")]
    [DataRow(FileAttributes.Directory | FileAttributes.Hidden, "hidden")]
    [DataRow(FileAttributes.ReadOnly | FileAttributes.Archive, "readonly-archive")]
    [DataRow(FileAttributes.ReadOnly | FileAttributes.Hidden | FileAttributes.System | FileAttributes.Archive, "readonly-hidden-system-archive")]
    public void FormatWindowsFlags_OnWindows_MatchesEza(FileAttributes attributes, string expected)
    {
        string text = PermissionsFormatter.FormatWindowsFlags(attributes);

        Assert.AreEqual(expected, text);
    }
}
