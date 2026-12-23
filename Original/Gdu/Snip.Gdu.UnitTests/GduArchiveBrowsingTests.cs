using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Gdu;

/// <summary>When <c>--archive-browsing</c> shows what an archive holds, as measured with gdu 6.0.0.</summary>
[TestClass]
public sealed class GduArchiveBrowsingTests
{
    [TestMethod]
    [DataRow("--sequential")]
    [DataRow("-D")]
    public void Run_ListingOfAScanThatReadsArchives_ShowsThemAsDirectories(string option)
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-archive-").FullName;
        try
        {
            string[] arguments = option == "-D" ? [option, Path.Combine(directory, "x.db")] : [option];

            (int exitCode, string output, string error) = MachineWithATar().Run(["-npaC", "--archive-browsing", .. arguments, "/work/z"]);

            Assert.AreEqual((0, string.Empty), (exitCode, error));
            Assert.AreEqual("T   1.0 KiB           1 /a.tar\n", output);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    [DataRow("-npa")]
    [DataRow("-npa", "--top", "0")]
    public void Run_PlainListing_ShowsArchivesAsFiles(params string[] arguments)
    {
        (int exitCode, string output, _) = MachineWithATar().Run([.. arguments, "--archive-browsing", "/work/z"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("    1.0 KiB a.tar\n", output);
    }

    [TestMethod]
    [DataRow("      0 B /work/z/a.tar/f\n", "-npa", "-t", "3")]
    [DataRow("  1.0 KiB /work/z\n  1.0 KiB /work/z/a.tar\n      0 B /work/z/a.tar/f\n", "-npa", "--depth", "2")]
    public void Run_TopOrDepth_ListsWhatArchivesHold(string expected, params string[] arguments)
    {
        (int exitCode, string output, _) = MachineWithATar().Run([.. arguments, "--archive-browsing", "/work/z"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Run_Export_HoldsWhatArchivesHold()
    {
        (_, string output, _) = MachineWithATar().Run("-np", "-o", "-", "--output-attrs", "name,items", "--archive-browsing", "/work/z");

        StringAssert.EndsWith(output, "[{\"name\":\"/work/z\",\"items\":3},\n[{\"name\":\"a.tar\",\"items\":2},\n{\"name\":\"f\"}]]]\n");
    }

    [TestMethod]
    public void Run_ArchiveCompressedWithBzip2OrXz_SaysItIsNotYetPorted()
    {
        GduTestMachine machine = MachineWithATar();
        machine.Disk.AddFile("/work/z/b.tar.xz", 10);

        (int exitCode, string output, string error) = machine.Run("-npa", "--depth", "2", "--archive-browsing", "/work/z");

        Assert.AreEqual((SnipExitCodes.UsageError, string.Empty), (exitCode, output));
        Assert.AreEqual("snip disk: cannot browse '/work/z/b.tar.xz': tar archives compressed with bzip2 or xz are not yet ported from gdu\n", error);
        Assert.AreEqual(0, machine.Run("-npa", "--archive-browsing", "/work/z").ExitCode);
    }

    private static GduTestMachine MachineWithATar()
    {
        GduTestMachine machine = new();
        machine.Disk.AddDirectory("/work/z").AddFile("/work/z/a.tar", TarHoldingAnEmptyFile("f"));
        return machine;
    }

    // One header and a block of zeros.
    private static byte[] TarHoldingAnEmptyFile(string name)
    {
        byte[] tar = new byte[1024];
        Encoding.ASCII.GetBytes(name).CopyTo(tar, 0);
        tar[156] = (byte)'0';
        tar.AsSpan(148, 8).Fill((byte)' ');
        Encoding.ASCII.GetBytes(Convert.ToString(tar.Sum(value => value), 8).PadLeft(6, '0') + "\0 ").CopyTo(tar, 148);
        return tar;
    }
}
