using System.Text;
using Snip.SideEffects;

namespace Snip.Gdu.Tui.Actions.Export;

[TestClass]
public sealed class ExportFilesTests
{
    private readonly ExportFiles files = new(OperatingSystem.IsWindows());
    private string folder = string.Empty;

    [TestInitialize]
    public void CreateFolder() => folder = Directory.CreateTempSubdirectory("snip-gdu-export-").FullName;

    [TestCleanup]
    public void DeleteFolder() => Directory.Delete(folder, recursive: true);

    [TestMethod]
    [DataRow(null)]
    [DataRow("short")]
    [DataRow("a longer content than the export is")]
    [DataRow("sameLENGTH")]
    public void Write_AnyTarget_HoldsExactlyTheExport(string? held)
    {
        string path = In("export.json");
        if (held is not null)
        {
            File.WriteAllText(path, held);
        }

        string? error = files.Write(path, Bytes("new export"));

        Assert.IsNull(error);
        Assert.AreEqual("new export", File.ReadAllText(path));
    }

    [TestMethod]
    public void Write_Refused_SaysSoAndLeavesNothing()
    {
        string path = In("export.json");
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        string? error = files.Write(path, Bytes("x"));

        Assert.StartsWith("Error creating file: ", error);
        Assert.IsFalse(File.Exists(path));
    }

    [TestMethod]
    public void Write_ADirectory_SaysItIsOne()
    {
        string? error = files.Write(folder, Bytes("x"));

        Assert.AreEqual($"Error creating file: open {folder}: is a directory", error);
    }

    [TestMethod]
    public void Write_IntoAMissingDirectory_SaysWhatGdusSystemCallSays()
    {
        string path = In(Path.Combine("missing", "export.json"));
        string reason = OperatingSystem.IsWindows() ? "The system cannot find the path specified." : "no such file or directory";

        Assert.AreEqual($"Error creating file: open {path}: {reason}", files.Write(path, Bytes("x")));
    }

    [TestMethod]
    public void Write_AnEmptyName_SaysThereIsNoSuchFile()
    {
        string reason = OperatingSystem.IsWindows() ? "The system cannot find the file specified." : "no such file or directory";

        Assert.AreEqual($"Error creating file: open : {reason}", files.Write(string.Empty, Bytes("x")));
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the file specified.")]
    [DataRow(false, "no such file or directory")]
    public void Write_AnEmptyName_IsWordedAsTheSystemDoes(bool isWindows, string reason) =>
        Assert.AreEqual($"Error creating file: open : {reason}", new ExportFiles(isWindows).Write(string.Empty, Bytes("x")));

    [TestMethod]
    public void Write_AReadOnlyFile_IsDeniedAndKeepsIt()
    {
        string path = In("export.json");
        File.WriteAllText(path, "kept");
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            string? error = files.Write(path, Bytes("new"));

            // The superuser writes it all the same.
            if (OperatingSystem.IsWindows() || !Environment.IsPrivilegedProcess)
            {
                string reason = OperatingSystem.IsWindows() ? "Access is denied." : "permission denied";
                Assert.AreEqual($"Error creating file: open {path}: {reason}", error);
                Assert.AreEqual("kept", File.ReadAllText(path));
            }
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }

    [TestMethod]
    [DataRow("a longer export than what was held")]
    [DataRow("x")]
    public void Write_FailingWhileItGrowsOrOverwrites_SaysSo(string export)
    {
        string path = In("export.json");
        File.WriteAllText(path, "held");
        ExportFiles full = new(OperatingSystem.IsWindows())
        {
            WriteBytes = (file, bytes) =>
            {
                file.Write(bytes.Span[..1]);
                throw new IOException("full", 112);
            },
        };

        string? error = full.Write(path, Bytes(export));

        Assert.StartsWith($"Error writing to file: write {path}: ", error);
        Assert.AreEqual(export.Length > 4 ? "held" : "xeld", File.ReadAllText(path));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Write_TheNulDevice_Passes() => Assert.IsNull(files.Write("NUL", Bytes("x")));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Write_ALink_WritesWhatItNamesAndKeepsTheLink()
    {
        string target = In("target.json");
        string link = In("export.json");
        File.CreateSymbolicLink(link, target);

        string? error = files.Write(link, Bytes("new"));

        Assert.IsNull(error);
        Assert.AreEqual("new", File.ReadAllText(target));
        Assert.AreEqual(target, new FileInfo(link).LinkTarget);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Write_ADevice_Passes() => Assert.IsNull(files.Write("/dev/null", Bytes("x")));

    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

    private string In(string name) => Path.Combine(folder, name);
}
