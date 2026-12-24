using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Gdu;

/// <summary>When <c>--archive-browsing</c> shows what an archive holds, as measured with gdu 6.0.0.</summary>
[TestClass]
public sealed class GduArchiveBrowsingTests
{
    // A tar file of huge, 1 MiB of zeros, and after, by bzip2 1.0.8.
    private const string Bzip2OfATar = "QlpoOTFBWSZTWfr3pL4AIHJbgNyAQAB/gAAMY8AeAACIIACShKmmp6QAZBo2oFSURp6TIHqAG/+/GbEVRIAVukiQB11yWc1KZ6WlkSAKiqpqwkYKQq9+GMml2TEjMWEyQMwbEiKiQoXslwU+Kp5Z6qKOWd2iRAGwu5IpwoSH170l8A==";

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
    public void Run_ArchiveCompressedWithBzip2OrXz_ListsWhatItHolds()
    {
        GduTestMachine machine = MachineWithATar();
        machine.Disk.AddFile("/work/z/b.tar.bz2", Convert.FromBase64String(Bzip2OfATar)).AddFile("/work/z/c.txz", 10);

        (int exitCode, string output, string error) = machine.Run("-npa", "--depth", "2", "--archive-browsing", "/work/z");

        Assert.AreEqual((0, string.Empty), (exitCode, error));
        Assert.AreEqual("  1.1 KiB /work/z\n  1.0 KiB /work/z/a.tar\n      0 B /work/z/a.tar/f\n    130 B /work/z/b.tar.bz2\n  1.0 MiB /work/z/b.tar.bz2/huge\n      0 B /work/z/b.tar.bz2/after\n     10 B /work/z/c.txz\n", output);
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
