using System.Security.Cryptography;
using System.Text;
using Snip.Bat.UserFiles;
using Snip.SideEffects;

namespace Snip.Bat.Cache;

/// <summary><c>snip view cache</c>. The help is pinned by the length and SHA-256 of the bytes the pinned bat 0.27.0 (Windows
/// x64) printed to a file, and the messages of <c>--clear</c> as it printed them, measured 2026-12-22.</summary>
[TestClass]
public sealed class BatCacheRunTests
{
    [TestMethod]
    [DataRow("cache", 638, "cb78307e6c6e69502a588ab269b4a98189eb2756ab2291e8b25158b75b939f15")]
    [DataRow("cache -h", 646, "c5f0d9f72c66e6be792585d07085c802b5984b57a16123796e65b2a4c32e4a2b")]
    [DataRow("cache -ch", 646, "c5f0d9f72c66e6be792585d07085c802b5984b57a16123796e65b2a4c32e4a2b")]
    [DataRow("cache -h --help", 646, "c5f0d9f72c66e6be792585d07085c802b5984b57a16123796e65b2a4c32e4a2b")]
    [DataRow("cache --help", 722, "aa2a9f22262c2f77bfdab99fac24f73c94712cb6a3e678767a165800767fc921")]
    [DataRow("cache --clear --help --bogus", 722, "aa2a9f22262c2f77bfdab99fac24f73c94712cb6a3e678767a165800767fc921")]
    public void Run_NoArgumentsOrHelp_PrintsBatsHelpAndChangesNothing(string arguments, int length, string sha256)
    {
        BatTestSystem system = new();

        BatRunResult result = system.Run(arguments.Split(' '));

        // The binary measured is bat.exe; elsewhere the usage line says bat.
        byte[] measured = Encoding.UTF8.GetBytes(result.Output.Replace($"Usage: {BatCommand.ProgramName} cache ", "Usage: bat.exe cache ", StringComparison.Ordinal));
        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual(string.Empty, result.Error);
        Assert.HasCount(length, measured);
        Assert.AreEqual(sha256, Convert.ToHexStringLower(SHA256.HashData(measured)));
        Assert.IsEmpty(system.UserFiles.Changes);
    }

    [TestMethod]
    public void Run_ClearWithoutACache_SaysNothingIsPresentAndDeletesNothing()
    {
        BatTestSystem system = new();

        BatRunResult result = system.Run("cache", "--clear");

        Assert.AreEqual(
            new BatRunResult(0, "Clearing theme set cache ... skipped (not present)\nClearing syntax set cache ... skipped (not present)\nClearing metadata file ... skipped (not present)\n", string.Empty),
            result);
        Assert.IsEmpty(system.UserFiles.Changes);
    }

    [TestMethod]
    public void Run_Clear_DeletesBatsThreeFilesFromTheCacheDirectory()
    {
        BatTestSystem system = new();
        system.Variables["BAT_CACHE_PATH"] = "/k";
        string[] cached = [.. new[] { "themes.bin", "syntaxes.bin", "metadata.yaml" }.Select(name => Path.Combine("/k", name))];
        foreach (string path in cached.Append(Path.Combine("/k", "acknowledgements.bin")))
        {
            system.UserFiles.Files[path] = [];
        }

        BatRunResult result = system.Run("cache", "-c");

        Assert.AreEqual(new BatRunResult(0, "Clearing theme set cache ... okay\nClearing syntax set cache ... okay\nClearing metadata file ... okay\n", string.Empty), result);
        CollectionAssert.AreEqual(cached.Select(path => "delete " + path).ToArray(), system.UserFiles.Changes);
    }

    [TestMethod]
    public void Run_ClearThatFails_ReportsItAndGoesOn()
    {
        BatTestSystem system = new();
        string themes = Path.Combine("/t", "themes.bin");
        string metadata = Path.Combine("/t", "metadata.yaml");
        system.UserFiles.Errors[themes] = "Access is denied. (os error 5)";
        system.UserFiles.Files[metadata] = [];

        BatRunResult result = system.Run("cache", "--clear", "--target", "/t");

        Assert.AreEqual(
            new BatRunResult(0, $"Clearing theme set cache ... could not remove the cache file {RustDebugText.Quote(themes)}: Access is denied. (os error 5)\nClearing syntax set cache ... skipped (not present)\nClearing metadata file ... okay\n", string.Empty),
            result);
    }

    [TestMethod]
    public void Run_ClearOnDisk_LeavesEverythingElse()
    {
        WithCacheOnDisk((system, cache) =>
        {
            BatRunResult result = system.Run("cache", "--clear");

            Assert.AreEqual(new BatRunResult(0, "Clearing theme set cache ... okay\nClearing syntax set cache ... okay\nClearing metadata file ... okay\n", string.Empty), result);
            CollectionAssert.AreEqual(new[] { "beside.txt", "cache", "other.txt", "sub", "themes.bin", "themes.bin" }, Names(cache.Parent!));
            Assert.IsTrue(File.Exists(Path.Combine(cache.FullName, "sub", "themes.bin")));
            Assert.IsTrue(File.Exists(Path.Combine(cache.Parent!.FullName, "themes.bin")));
        });
    }

    [TestMethod]
    public void Run_ClearWhereSideEffectsAreRefused_DeletesNothing()
    {
        WithCacheOnDisk((system, cache) =>
        {
            string[] before = Names(cache.Parent!);
            using SideEffectRefusalScope refusal = SideEffectGate.StartRefusing();

            BatRunResult result = system.Run("cache", "--clear");

            CollectionAssert.AreEqual(before, Names(cache.Parent!));
            StringAssert.Contains(result.Output, " is not allowed here\n");
            StringAssert.Contains(refusal.FirstRefusal, "themes.bin");
        });
    }

    // A cache directory with bat's files, others beside them, and files of the same names around it.
    private static void WithCacheOnDisk(Action<BatTestSystem, DirectoryInfo> test)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-view-");
        try
        {
            DirectoryInfo cache = directory.CreateSubdirectory("cache");
            _ = cache.CreateSubdirectory("sub");
            foreach (string name in new[] { "themes.bin", "beside.txt", "cache/themes.bin", "cache/syntaxes.bin", "cache/metadata.yaml", "cache/other.txt", "cache/sub/themes.bin" })
            {
                File.WriteAllText(Path.Combine(directory.FullName, name), "x");
            }

            BatTestSystem system = new() { UserFilesOnDisk = new DiskBatUserFiles(OperatingSystem.IsWindows()) };
            system.Variables["BAT_CACHE_PATH"] = cache.FullName;
            test(system, cache);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static string[] Names(DirectoryInfo directory) =>
        [.. directory.EnumerateFileSystemInfos("*", SearchOption.AllDirectories).Select(entry => entry.Name).Order(StringComparer.Ordinal)];
}
