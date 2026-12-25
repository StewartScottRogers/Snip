using Snip.Gdu.Options;

namespace Snip.Gdu;

[TestClass]
public sealed class GduDiskRunTests
{
    [TestMethod]
    [DataRow(true, false, "")]
    [DataRow(false, true, "")]
    [DataRow(true, true, "n")]
    [DataRow(false, true, "i")]
    [DataRow(true, true, "iv")]
    [DataRow(true, true, "io")]
    [DataRow(true, true, "iP")]
    [DataRow(true, true, "ip")]
    [DataRow(true, true, "is")]
    [DataRow(true, true, "it")]
    [DataRow(true, false, "v")]
    public void RunsNonInteractively_Options_DecidesAsGdu(bool expected, bool terminal, string set)
    {
        GduOptions options = new()
        {
            NonInteractive = set.Contains('n'),
            Interactive = set.Contains('i'),
            Version = set.Contains('v'),
            OutputFile = set.Contains('o') ? "x.json" : "",
            NoPrefix = set.Contains('P'),
            NoProgress = set.Contains('p'),
            Summarize = set.Contains('s'),
            Top = set.Contains('t') ? 1 : 0,
        };

        Assert.AreEqual(expected, GduDiskRun.RunsNonInteractively(options, terminal));
    }

    /// <summary>Beside each path that is not UTF-8 stands the one .NET reads for it.</summary>
    [TestMethod]
    [DataRow("       20 B in\n", "u/d\uFFFD")]
    [DataRow("       20 B in\n", "-i", "/none", "--", "u/d\uFFFD")]
    [DataRow("        2 B /d\uFFFD\n", "-i", "/work/u/d\uFFFD", "/work/u")]
    [DataRow("        2 B /d\uFFFD\n", "--ignore-dirs=/none,u/d\uFFFD", "u")]
    public void Run_PathThatIsNotUtf8_IsReadByItsBytes(string expected, params string[] arguments)
    {
        GduTestMachine machine = new() { KeepArgumentBytes = given => [.. given.Select(argument => argument.Replace('\uFFFD', '\uDCFF'))] };
        machine.Disk.AddDirectory("/work/u").AddDirectory("/work/u/d\uDCFF").AddFile("/work/u/d\uDCFF/in", 10).AddDirectory("/work/u/d\uFFFD").AddFile("/work/u/d\uFFFD/other", 1);

        (int exitCode, string output, string error) = machine.Run(["-np", .. arguments]);

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_ArgumentsByTheirBytesThatDoNotParse_KeepsThePathsDotNetGave()
    {
        GduTestMachine machine = new() { KeepArgumentBytes = _ => ["--nosuch"] };

        Assert.AreEqual(new GduTestMachine().Run("-np", "t"), machine.Run("-np", "t"));
    }

    /// <summary>Each as gdu 6.0.0 printed fixture t to a pipe with the variable set.</summary>
    [TestMethod]
    [DataRow("BLOCK_SIZE", "kB", "        6kB /a\n        1kB /.h\n        1kB /c\n", "-npa", "t")]
    [DataRow("BLOCK_SIZE", "kB", "      7kB t\n", "-npsa", "t")]
    [DataRow("BLOCK_SIZE", "1000", "          6           3 /a\n          1           1 /.h\n          1           1 /c\n", "-npaC", "t")]
    [DataRow("BLOCKSIZE", "k", "         6k /a\n         1k /.h\n         1k /c\n", "-npa", "t")]
    [DataRow("BLOCK_SIZE", "si", "     6.0 kB /a\n      300 B /.h\n        1 B /c\n", "-npa", "t")]
    [DataRow("BLOCK_SIZE", "x", "    5.9 KiB /a\n      300 B /.h\n        1 B /c\n", "-npa", "t")]
    [DataRow("BLOCK_SIZE", "kB", "    5.9 KiB /a\n    0.3 KiB /.h\n    0.0 KiB /c\n", "-npak", "t")]
    [DataRow("BLOCK_SIZE", "kB", "       6000 /a\n        300 /.h\n          1 /c\n", "-npa", "--no-prefix", "t")]
    public void Run_BlockSizeVariable_ListsSizesAsGduDoes(string variable, string value, string expected, params string[] arguments)
    {
        GduTestMachine machine = new();
        machine.Variables[variable] = value;

        (int exitCode, string output, string error) = machine.Run(arguments);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(string.Empty, error);
    }
}
