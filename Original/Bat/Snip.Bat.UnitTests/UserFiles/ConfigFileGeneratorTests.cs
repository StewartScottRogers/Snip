using System.Security.Cryptography;
using System.Text;
using Snip.SideEffects;

namespace Snip.Bat.UserFiles;

/// <summary><c>snip view --generate-config-file</c>, with the messages of the pinned bat 0.27.0 and the length and SHA-256 of
/// the file it wrote, measured 2026-12-22 in a temporary directory.</summary>
[TestClass]
public sealed class ConfigFileGeneratorTests
{
    private const string ConfigSha256 = "9d3477f8dec6ed3335030530c1df3e67b3f108683f733910f2f2ea9aa4d8df8e";

    private static readonly string Config = Path.Combine("/config/bat", "config");

    [TestMethod]
    public void Run_NoConfigFile_CreatesItsDirectoryAndWritesBatsDefault()
    {
        BatTestSystem system = new();

        BatRunResult result = system.Run("--generate-config-file");

        Assert.AreEqual(new BatRunResult(0, $"Success! Config file written to {Config}\n", string.Empty), result);
        CollectionAssert.AreEqual(new[] { "create " + Path.GetDirectoryName(Config), "write " + Config }, system.UserFiles.Changes);
        AssertIsBatsDefault(system.UserFiles.Files[Config]);
    }

    [TestMethod]
    [DataRow("y\n")]
    [DataRow("Y\r\n")]
    [DataRow(" y \n")]
    public void Run_ConfigFileExistsAndTheAnswerIsYes_ReplacesIt(string answer)
    {
        BatTestSystem system = new() { StandardInput = answer };
        system.UserFiles.Files[Config] = "--style=full\n"u8.ToArray();

        BatRunResult result = system.Run("--generate-config-file");

        Assert.AreEqual(new BatRunResult(0, $"A config file already exists at: {Config}\nOverwrite? (y/N): Success! Config file written to {Config}\n", string.Empty), result);
        CollectionAssert.AreEqual(new[] { "write " + Config }, system.UserFiles.Changes);
        AssertIsBatsDefault(system.UserFiles.Files[Config]);
    }

    [TestMethod]
    [DataRow("n\n")]
    [DataRow("yes\n")]
    [DataRow("\n")]
    [DataRow("")]
    public void Run_ConfigFileExistsAndTheAnswerIsNotYes_LeavesIt(string answer)
    {
        BatTestSystem system = new() { StandardInput = answer };
        system.UserFiles.Files[Config] = "--style=full\n"u8.ToArray();

        BatRunResult result = system.Run("--generate-config-file");

        Assert.AreEqual(new BatRunResult(0, $"A config file already exists at: {Config}\nOverwrite? (y/N): ", string.Empty), result);
        Assert.IsEmpty(system.UserFiles.Changes);
    }

    [TestMethod]
    public void Run_FileCannotBeWritten_ReportsBatsErrorAndExitsOne()
    {
        BatTestSystem system = new();
        system.UserFiles.Errors[Config] = "Access is denied. (os error 5)";

        BatRunResult result = system.Run("--generate-config-file");

        Assert.AreEqual(new BatRunResult(1, string.Empty, $"{BatRunResult.ErrorPrefix}Failed to create config file at '{Config}': Access is denied. (os error 5)\n"), result);
    }

    [TestMethod]
    public void Run_DirectoryCannotBeCreated_ReportsTheSystemsErrorAloneAndExitsOne()
    {
        BatTestSystem system = new();
        system.UserFiles.Errors[Path.GetDirectoryName(Config)!] = "Cannot create a file when that file already exists. (os error 183)";

        BatRunResult result = system.Run("--generate-config-file");

        Assert.AreEqual(new BatRunResult(1, string.Empty, BatRunResult.ErrorPrefix + "Cannot create a file when that file already exists. (os error 183)\n"), result);
        CollectionAssert.AreEqual(new[] { "create " + Path.GetDirectoryName(Config) }, system.UserFiles.Changes);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("/")]
    public void Run_ConfigPathWithoutADirectory_ReportsBatsErrorAndExitsOne(string path)
    {
        BatTestSystem system = new();
        system.Variables["BAT_CONFIG_PATH"] = path;

        BatRunResult result = system.Run("--generate-config-file");

        Assert.AreEqual(new BatRunResult(1, string.Empty, $"{BatRunResult.ErrorPrefix}Unable to write config file to: {path}\n"), result);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_OnDisk_WritesTheFileUnlessSideEffectsAreRefused(bool refused)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-view-");
        try
        {
            string path = Path.Combine(directory.FullName, "new", "config");
            BatTestSystem system = new() { UserFilesOnDisk = new DiskBatUserFiles(OperatingSystem.IsWindows()) };
            system.Variables["BAT_CONFIG_PATH"] = path;
            using SideEffectRefusalScope? refusal = refused ? SideEffectGate.StartRefusing() : null;

            BatRunResult result = system.Run("--generate-config-file");

            Assert.AreEqual(refused ? 1 : 0, result.ExitCode, result.Error);
            Assert.AreEqual(refused, refusal?.FirstRefusal is not null);
            Assert.AreEqual(refused, directory.GetFileSystemInfos().Length == 0);
            Assert.AreEqual(!refused, File.Exists(path));
            if (!refused)
            {
                AssertIsBatsDefault(File.ReadAllBytes(path));
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static void AssertIsBatsDefault(byte[] written)
    {
        Assert.HasCount(1114, written, Encoding.UTF8.GetString(written));
        Assert.AreEqual(ConfigSha256, Convert.ToHexStringLower(SHA256.HashData(written)));
    }
}
