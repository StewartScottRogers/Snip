using Snip.SideEffects;

namespace Snip.Gdu;

[TestClass]
public sealed class GduConfigWriterTests
{
    [TestMethod]
    public void Run_WriteConfig_WritesTheSettingsAndListsAsGduDoes()
    {
        using TemporaryDirectory directory = new();

        (int exitCode, string output, string error) = new GduTestMachine().Run("-npa", "--write-config", "--config-file", directory["c.yaml"], "t");

        Assert.AreEqual(0, exitCode);
        StringAssert.EndsWith(output, "/c\n");
        Assert.AreEqual($"gdu: ignoring the config file: {directory["c.yaml"]}: open {directory["c.yaml"]}: no such file or directory\n", error);
        Assert.AreEqual("show-apparent-size: true\nnon-interactive: true\nno-progress: true\n", File.ReadAllText(directory["c.yaml"]));
    }

    [TestMethod]
    public void Run_WriteConfigOverAFile_KeepsItsSettings()
    {
        using TemporaryDirectory directory = new();
        const string Before = "# mine\nsorting: {by: name}\nno-color: true\n";
        File.WriteAllText(directory["c.yaml"], Before);
        GduTestMachine machine = new();
        machine.ConfigFiles.Files[directory["c.yaml"]] = Before;

        (int exitCode, _, string error) = machine.Run("-n", "--write-config", "--config-file", directory["c.yaml"], "t");

        Assert.AreEqual((0, string.Empty), (exitCode, error));
        Assert.AreEqual("sorting:\n    by: name\nno-color: true\nnon-interactive: true\n", File.ReadAllText(directory["c.yaml"]));
    }

    [TestMethod]
    public void Run_WriteConfigAndLogToTheSameFile_LeavesTheLog()
    {
        using TemporaryDirectory directory = new();

        Assert.AreEqual(0, new GduTestMachine().Run("-np", "--write-config", "--config-file", directory["f"], "-l", directory["f"], "t").ExitCode);

        StringAssert.StartsWith(File.ReadAllText(directory["f"]), "time=");
    }

    // The home directory of the test machine, /home, is never touched: this one is a temporary directory's.
    [TestMethod]
    public void Run_WriteConfigWithoutAName_WritesTheDefaultFile()
    {
        using TemporaryDirectory directory = new();
        GduTestMachine machine = new();
        machine.ConfigFiles.Home = directory.Path;

        Assert.AreEqual(0, machine.Run("-n", "--write-config", "--config-file=", "t").ExitCode);

        Assert.AreEqual("non-interactive: true\n", File.ReadAllText(directory[".gdu.yaml"]));
    }

    [TestMethod]
    public void Run_WriteConfigWithoutAHomeDirectory_IsGdusError()
    {
        GduTestMachine machine = new();
        machine.ConfigFiles.Home = null;

        Assert.AreEqual((1, string.Empty, "Error: error writing config file : open : no such file or directory\n"), machine.Run("-n", "--write-config", "t"));
    }

    [TestMethod]
    public void Run_WriteConfigToADirectory_IsGdusErrorAndNothingIsScanned()
    {
        using TemporaryDirectory directory = new();

        (int exitCode, string output, string error) = new GduTestMachine().Run("-n", "--write-config", "--config-file", directory.Path, "t");

        Assert.AreEqual((1, string.Empty), (exitCode, output));
        Assert.AreEqual($"Error: error writing config file {directory.Path}: open {directory.Path}: is a directory\n", error);
    }

    [TestMethod]
    public void Run_WriteConfigWithHelp_WritesNothing()
    {
        using TemporaryDirectory directory = new();

        new GduTestMachine().Run("--write-config", "--config-file", directory["c.yaml"], "-h");

        Assert.IsFalse(File.Exists(directory["c.yaml"]));
    }

    [TestMethod]
    public void Run_WriteConfigRefused_LeavesNothingBehind()
    {
        using TemporaryDirectory directory = new();
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => new GduTestMachine().Run("-n", "--write-config", "--config-file", directory["c.yaml"], "t"));

        Assert.IsEmpty(Directory.GetFileSystemEntries(directory.Path));
    }

    [TestMethod]
    public void FindWriteFailure_FullDisk_IsTheSystemsReason()
    {
        using FullDiskStream full = new();

        Assert.AreEqual("write c.yaml: disk full", GduConfigWriter.FindWriteFailure(full, "c.yaml", "x"));
    }
}
