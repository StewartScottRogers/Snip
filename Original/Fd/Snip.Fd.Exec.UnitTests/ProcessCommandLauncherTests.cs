using Snip.SideEffects;

namespace Snip.Fd.Exec;

/// <summary>What <see cref="ProcessCommandLauncher"/> does without starting anything; Snip.Fd.Exec.IntegrationTests start real commands.</summary>
[TestClass]
public sealed class ProcessCommandLauncherTests
{
    public required TestContext TestContext { get; init; }

    [TestMethod]
    public async Task LaunchAsync_ProgramsRefused_StartsNothing()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-fd-refused-");
        try
        {
            string marker = Path.Combine(directory.FullName, "ran");
            string[] command = OperatingSystem.IsWindows() ? ["cmd", "/c", "echo", "x>" + marker] : ["touch", marker];
            using SideEffectRefusalScope refusals = SideEffectGate.StartRefusing();
            ProcessCommandLauncher launcher = new(Stream.Null, Stream.Null, writeEachCommandWhole: false);

            await Assert.ThrowsAsync<IOException>(() => launcher.LaunchAsync(command, TestContext.CancellationToken));

            Assert.IsNotNull(refusals.FirstRefusal);
            Assert.IsFalse(File.Exists(marker));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
