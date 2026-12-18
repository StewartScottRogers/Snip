using System.Reflection.PortableExecutable;

namespace Snip.Api.AotConsumer;

[TestClass]
public sealed class SnipApiAotConsumerTests
{
    [AssemblyCleanup]
    public static void DeleteTemporaryDirectory() => PublishedConsumer.Cleanup();

    [TestMethod]
    [TestCategory("Integration")]
    public void Publish_Succeeds_With_Zero_Aot_Or_Trim_Warnings()
    {
        PublishedConsumer consumer = PublishedConsumer.Current;

        InconclusiveWhenToolchainIsMissing(consumer);

        Assert.AreEqual(0, consumer.Publish.ExitCode, "dotnet publish failed:" + Environment.NewLine + consumer.Publish.Output);
        Assert.IsEmpty(consumer.WarningLines, "dotnet publish warned:" + Environment.NewLine + string.Join(Environment.NewLine, consumer.WarningLines));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Published_Binary_Runs_And_Finds_Files()
    {
        PublishedConsumer consumer = PublishedConsumer.Current;
        InconclusiveWhenToolchainIsMissing(consumer);
        string fixture = Path.Combine(Path.GetTempPath(), "snip-aot-fixture-" + Guid.NewGuid().ToString("N")[..12]);
        try
        {
            Directory.CreateDirectory(Path.Combine(fixture, "sub"));
            File.WriteAllText(Path.Combine(fixture, "alpha.txt"), "a");
            File.WriteAllText(Path.Combine(fixture, "beta.json"), "{}");
            File.WriteAllText(Path.Combine(fixture, "sub", "gamma.txt"), "g");

            ProcessOutcome run = ProcessRunner.Run(consumer.ExecutablePath, [], fixture, TimeSpan.FromMinutes(2));

            Assert.AreEqual(0, run.ExitCode, run.Output);
            Assert.AreEqual(string.Empty, run.StandardError);
            string[] expected = ["alpha.txt", "beta.json", Path.Combine("sub", "gamma.txt")];
            string[] actual = [.. run.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Order(StringComparer.Ordinal)];
            CollectionAssert.AreEqual(expected.Order(StringComparer.Ordinal).ToArray(), actual);
        }
        finally
        {
            Directory.Delete(fixture, recursive: true);
        }
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Published_Output_Is_Native()
    {
        PublishedConsumer consumer = PublishedConsumer.Current;
        InconclusiveWhenToolchainIsMissing(consumer);

        byte[] header = new byte[4];
        using (FileStream stream = File.OpenRead(consumer.ExecutablePath))
        {
            stream.ReadExactly(header);
        }

        if (OperatingSystem.IsWindows())
        {
            using FileStream stream = File.OpenRead(consumer.ExecutablePath);
            using PEReader reader = new(stream);
            Assert.IsNull(reader.PEHeaders.CorHeader, "The executable has a CLR header, so it is managed.");
        }
        else if (OperatingSystem.IsMacOS())
        {
            // Mach-O 64-bit little endian (CF FA ED FE) or a universal binary (CA FE BA BE).
            Assert.IsTrue(header is [0xCF, 0xFA, 0xED, 0xFE] or [0xCA, 0xFE, 0xBA, 0xBE], "Not a Mach-O file: " + Convert.ToHexString(header));
        }
        else
        {
            CollectionAssert.AreEqual(new byte[] { 0x7F, (byte)'E', (byte)'L', (byte)'F' }, header);
        }

        Assert.IsFalse(File.Exists(Path.Combine(consumer.PublishDirectory, "AotConsumer.dll")), "A managed AotConsumer.dll sits beside the executable.");
    }

    [TestMethod]
    [TestCategory("Integration")]
    public void Native_Symbols_Sit_Beside_The_Binary()
    {
        PublishedConsumer consumer = PublishedConsumer.Current;
        InconclusiveWhenToolchainIsMissing(consumer);

        string[] entries = [.. Directory.EnumerateFileSystemEntries(consumer.PublishDirectory).Select(Path.GetFileName).OfType<string>()];

        bool found = OperatingSystem.IsWindows()
            ? entries.Contains("AotConsumer.pdb")
            : OperatingSystem.IsMacOS()
                ? Directory.Exists(Path.Combine(consumer.PublishDirectory, "AotConsumer.dSYM"))
                : entries.Contains("AotConsumer.dbg") || entries.Contains("AotConsumer.debug");
        Assert.IsTrue(found, "No native symbol file beside the binary. The publish directory holds: " + string.Join(", ", entries));
    }

    // The ILCompiler runtime pack or the platform C toolchain is missing: not a Snip failure, and never a
    // warning (a publish that warned fails the first test).
    private static void InconclusiveWhenToolchainIsMissing(PublishedConsumer consumer)
    {
        if (consumer.Publish.ExitCode == 0)
        {
            return;
        }

        string output = consumer.Publish.Output;
        bool offline = output.Contains("NU1101", StringComparison.Ordinal) && output.Contains("ILCompiler", StringComparison.OrdinalIgnoreCase);
        bool noLinker = output.Contains("Platform linker not found", StringComparison.OrdinalIgnoreCase)
            || output.Contains("Unable to find vswhere", StringComparison.OrdinalIgnoreCase);
        if (offline || noLinker)
        {
            Assert.Inconclusive("The Native AOT toolchain is not available on this machine:" + Environment.NewLine + output);
        }
    }
}
