using Snip.Command.Abstractions;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Windows;

namespace Snip.Gdu;

/// <summary><c>snip disk</c>'s listing of a real junction in a temporary directory, as the pinned gdu.exe lists it (ADR-0219).</summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class GduJunctionTests
{
    private readonly string _top = Directory.CreateTempSubdirectory("snip-gdu-junction-").FullName;

    [TestInitialize]
    public void CreateTree()
    {
        string scanned = Directory.CreateDirectory(Path.Join(_top, "scanned")).FullName;
        string target = Directory.CreateDirectory(Path.Join(_top, "target")).FullName;
        File.WriteAllText(Path.Join(target, "file"), "not counted");
        DirectoryJunction.Create(Path.Join(scanned, "junc"), target);
    }

    [TestCleanup]
    public void DeleteTree() => DirectoryJunction.DeleteTree(_top);

    [TestMethod]
    [DataRow("-npa")]
    [DataRow("-npa --show-symlink-target")]
    [DataRow("-npaL --show-symlink-target")]
    public void Run_DirectoryWithAJunction_ListsItWithNoFlagSizeOrTarget(string options)
    {
        GduEnvironment environment = new GduTestMachine(windows: true).Environment() with { ScanFiles = new SystemScanFileSystem() };
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new GduCommand(environment).Run(
            new SnipInvocation([.. options.Split(' '), Path.Join(_top, "scanned")], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual("        0 B junc\n", output.ToString());
        Assert.AreEqual(string.Empty, error.ToString());
        Assert.AreEqual(0, exitCode);
    }
}
