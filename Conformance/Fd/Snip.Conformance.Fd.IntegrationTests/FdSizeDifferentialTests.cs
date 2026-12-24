using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 with <c>-S</c>/<c>--size</c> on one tree of files, directories, links and, on Linux
/// and macOS, a named pipe, and compares exit code, standard error and the lines of standard output.
/// </summary>
/// <remarks>The lines are sorted first, because fd's walk order is not stable.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdSizeDifferentialTests
{
    private const int OwnerMayReadAndWrite = 0x180;
    private const long SparseLength = 5_000_000_000;

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private static readonly int[] Lengths = [0, 1, 6, 999, 1000, 1001, 1023, 1024, 1025, 1_000_000, 1_048_576];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task EachUnitInBothCasesAndEachSign_MatchesFd()
    {
        string[] units = ["b", "k", "kb", "ki", "kib", "m", "mb", "mi", "mib", "g", "gb", "gi", "gib", "t", "tb", "ti", "tib", "Kb", "kI", "KiB"];
        string[][] commandLines =
        [
            .. from unit in units.Concat(units.Select(unit => unit.ToUpperInvariant())).Distinct()
               from sign in new[] { "+", "-", string.Empty }
               select new[] { "-S", sign + "1" + unit },
        ];

        await AssertMatchFdAsync(commandLines);
    }

    [TestMethod]
    public async Task ZeroAndLeadingZerosAndSizesPast64Bits_MatchFd() =>
        await AssertMatchFdAsync(
            [
                .. new[]
                {
                    "+0b", "-0b", "0b", "0k", "0001k", "000000000000000000000000001k", "5g", "+5g", "1\u212A",
                    "18446744073709551615b", "-18446744073709551615b", "18446744073709551616b", "+18446744073709551k", "+18446744073709552k",
                    "18014398509481983ki", "18014398509481984ki", "-18014398509481985ki", "16777215ti", "16777216ti", "+18446744073709551616k",
                }.Select(value => new[] { "--size", value }),
            ]);

    [TestMethod]
    public async Task MalformedSize_IsRefused_MatchesFd() =>
        await AssertMatchFdAsync(
            [
                .. new[]
                {
                    "", "1", "1000", "b", "k", "+k", "+", "-", " 1k", "1k ", "1 k", "1.5k", "1,000b", "1k+", "++1k", "+-1k", "-+1k", "--1k", "1kk", "1kbi",
                    "1bb", "1ib", "1p", "1e3b", "0x1b", "1byte", "1k\n", "\u0661k", "\uFF11k", "=1k", "-H", "--", "--help", "--hidden",
                }.SelectMany(value => new[] { new[] { "-S", value }, ["--size=" + value], ["-S" + value, "."] }),
            ]);

    [TestMethod]
    [DataRow("-S-1k")]
    [DataRow("-S=-1k")]
    [DataRow("--size -1k")]
    [DataRow("-HS+1k")]
    [DataRow("-HS -1k")]
    [DataRow("-HS .")]
    [DataRow("-S1kH")]
    [DataRow("-S")]
    [DataRow(". --size")]
    [DataRow("-S 1x --nope")]
    [DataRow("-S1x --nope")]
    [DataRow("-S 1x . --nope")]
    [DataRow("-S 1x -z")]
    [DataRow("-S 1x -H --nope")]
    [DataRow("-S 1x --hidden=x")]
    [DataRow("-S 1x -t")]
    [DataRow("-S 1x --help")]
    [DataRow("-S 1x -S 1k")]
    [DataRow("-d x --nope")]
    [DataRow("-t q -z")]
    [DataRow("-S 1k -t f --size 2k --hidden --nope")]
    [DataRow("--sise 1k x .")]
    [DataRow(". nosuch -S 1x")]
    [DataRow("( -S 1x")]
    public async Task ValueTakenAndErrorReported_MatchFd(string commandLine) => await AssertMatchFdAsync([commandLine.Split(' ')]);

    [TestMethod]
    [DataRow("-S +1k -S -1ki")]
    [DataRow("-S +1k -S -1k")]
    [DataRow("-S 1k -S 1ki")]
    [DataRow("-S-1k -S+1b -S-999b")]
    [DataRow("-S +0b -t d")]
    [DataRow("-S +0b -t f")]
    [DataRow("-S +0b -t e")]
    [DataRow("-S +0b -t l")]
    [DataRow("-S 6b -t l")]
    [DataRow("-S +0b -L")]
    [DataRow("-S 0b -L")]
    [DataRow("-S 1k -L")]
    [DataRow("-S +0b -L -t l")]
    [DataRow("-S +0b -L --show-errors")]
    [DataRow("-S +0b . to-folder")]
    [DataRow("-S +1k -e bin")]
    [DataRow("-S +1k --changed-within 1d")]
    [DataRow("-S +1k --changed-before 1d")]
    [DataRow("-S +1ki -d 1")]
    [DataRow("-S 1ki -a")]
    [DataRow("-S 6b six -x git hash-object")]
    [DataRow("-S 1ki -X git hash-object")]
    [DataRow("-S +9g -X git hash-object")]
    public async Task SeveralSizesAndOtherFilters_MatchFd(string commandLine) => await AssertMatchFdAsync([commandLine.Split(' ')]);

    private static void WriteTree(string root)
    {
        Directory.CreateDirectory(Path.Combine(root, "folder", "empty"));
        foreach (int length in Lengths)
        {
            File.WriteAllBytes(Path.Combine(root, $"f{length}.bin"), new byte[length]);
        }

        File.WriteAllBytes(Path.Combine(root, "folder", "inside"), new byte[2000]);
        using (FileStream sparse = File.Create(Path.Combine(root, "sparse")))
        {
            MarkSparse(sparse);
            sparse.SetLength(SparseLength);
        }

        File.CreateSymbolicLink(Path.Combine(root, "to-1000"), "f1000.bin");
        File.CreateSymbolicLink(Path.Combine(root, "to-link"), "to-1000");
        File.CreateSymbolicLink(Path.Combine(root, "six"), "f0.bin");
        File.CreateSymbolicLink(Path.Combine(root, "to-nothing"), "nowhere");
        Directory.CreateSymbolicLink(Path.Combine(root, "to-folder"), "folder");
        if (!OperatingSystem.IsWindows())
        {
            Assert.AreEqual(0, MakeNamedPipe(Path.Combine(root, "pipe"), OwnerMayReadAndWrite));
            File.CreateSymbolicLink(Path.Combine(root, "to-pipe"), "pipe");
            File.CreateSymbolicLink(Path.Combine(root, "to-device"), "/dev/null");
        }
    }

    // Elsewhere a file is sparse by itself where nothing was written.
    private static void MarkSparse(FileStream file)
    {
        if (OperatingSystem.IsWindows())
        {
            const uint SetSparse = 0x900C4;
            Assert.IsTrue(DeviceIoControl(file.SafeFileHandle.DangerousGetHandle(), SetSparse, 0, 0, 0, 0, out _, 0));
        }
    }

    private static string[] SortedLines(ProcessResult result) =>
        [.. Encoding.UTF8.GetString(result.StandardOutput.Span).Split('\n').Order(StringComparer.Ordinal)];

    private async Task AssertMatchFdAsync(string[][] commandLines)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-size-");
        try
        {
            string root = temporary.CreateSubdirectory("tree").FullName;
            WriteTree(root);
            foreach (string[] arguments in commandLines)
            {
                ProcessResult upstream = await RunAsync(fd, arguments, temporary.FullName, root);
                ProcessResult snip = await RunAsync(SnipExecutablePath, ["find", .. arguments], temporary.FullName, root);

                string shown = "fd " + string.Join(' ', arguments);
                Assert.AreEqual(upstream.ExitCode, snip.ExitCode, shown);
                Assert.AreEqual(Encoding.UTF8.GetString(upstream.StandardError.Span), Encoding.UTF8.GetString(snip.StandardError.Span), shown);
                CollectionAssert.AreEqual(SortedLines(upstream), SortedLines(snip), $"{shown}\n{ProcessResultComparer.DescribeDifferences(upstream, snip)}");
            }
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    // Neither program may read the configuration of the user who runs the tests.
    private Task<ProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, string home, string directory) =>
        new ChildProcessRunner().RunAsync(
            new ProcessCommand(executablePath, arguments, directory)
            {
                Environment = new Dictionary<string, string?>
                {
                    ["MSYSTEM"] = null,
                    ["HOME"] = home,
                    ["USERPROFILE"] = home,
                    ["APPDATA"] = home,
                    ["XDG_CONFIG_HOME"] = null,
                },
            },
            TestContext.CancellationToken);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(
        nint file, uint controlCode, nint input, uint inputLength, nint output, uint outputLength, out uint bytesReturned, nint overlapped);
}
