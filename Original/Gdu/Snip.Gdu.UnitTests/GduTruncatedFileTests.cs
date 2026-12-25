using System.Runtime.Versioning;
using Snip.SideEffects;

namespace Snip.Gdu;

[TestClass]
public sealed class GduTruncatedFileTests
{
    [TestMethod]
    public void Open_FileNewOrThere_IsEmpty()
    {
        using TemporaryDirectory directory = new();
        File.WriteAllText(directory["old"], "long old content");

        foreach (string name in new[] { "old", "new" })
        {
            using (FileStream? file = GduTruncatedFile.Open(directory[name], windows: false, out string? error))
            {
                Assert.IsNull(error);
                file!.WriteByte((byte)'x');
            }

            Assert.AreEqual("x", File.ReadAllText(directory[name]));
        }
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void Open_NewFileOffWindows_IsItsOwnersAlone()
    {
        using TemporaryDirectory directory = new();

        GduTruncatedFile.Open(directory["new"], windows: false, out _)!.Dispose();

        Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(directory["new"]));
    }

    // It cannot be emptied, having no length.
    [TestMethod]
    public void Open_NullDevice_Opens()
    {
        using FileStream? file = GduTruncatedFile.Open(OperatingSystem.IsWindows() ? "nul" : "/dev/null", windows: false, out string? error);

        Assert.IsNull(error);
        Assert.IsNotNull(file);
    }

    [TestMethod]
    [DataRow(true, "", "open : The system cannot find the file specified.")]
    [DataRow(false, "", "open : no such file or directory")]
    [DataRow(true, "\0", "open DIR/\0: invalid argument")]
    [DataRow(false, "\0", "open DIR/\0: invalid argument")]
    [DataRow(true, "no/x", "open DIR/no/x: The system cannot find the path specified.")]
    [DataRow(false, "no/x", "open DIR/no/x: no such file or directory")]
    [DataRow(true, ".", "open DIR/.: is a directory")]
    public void Open_NotAFileThatCanBeWritten_GivesGosError(bool windows, string name, string expected)
    {
        using TemporaryDirectory directory = new();
        string path = name.Length == 0 ? name : directory.Path + "/" + name;

        FileStream? file = GduTruncatedFile.Open(path, windows, out string? error);

        Assert.IsNull(file);
        Assert.AreEqual(expected.Replace("DIR", directory.Path, StringComparison.Ordinal), error);
    }

    [TestMethod]
    [DataRow(32, "The process cannot access the file because it is being used by another process.")]
    [DataRow(123, "The filename, directory name, or volume label syntax is incorrect.")]
    [DataRow(267, "The directory name is invalid.")]
    public void OpenFailure_WindowsErrorCode_IsItsText(int code, string reason)
    {
        Assert.AreEqual($"open x: {reason}", GduTruncatedFile.OpenFailure("x", new IOException("other words", unchecked((int)0x80070000) | code), windows: true));
    }

    [TestMethod]
    public void OpenFailure_DeniedOrUnknown_IsTheReason()
    {
        Assert.AreEqual("open x: Access is denied.", GduTruncatedFile.OpenFailure("x", new UnauthorizedAccessException(), windows: true));
        Assert.AreEqual("open x: disk on fire", GduTruncatedFile.OpenFailure("x", new IOException("disk on fire"), windows: false));
    }

    [TestMethod]
    public void Open_WritesAreRefused_LeavesTheDiskAsItWas()
    {
        using TemporaryDirectory directory = new();
        File.WriteAllText(directory["old"], "kept");
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => GduTruncatedFile.Open(directory["old"], windows: false, out _));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => GduTruncatedFile.Open(directory["new"], windows: false, out _));

        Assert.AreEqual("kept", File.ReadAllText(directory["old"]));
        Assert.IsFalse(File.Exists(directory["new"]));
    }
}
