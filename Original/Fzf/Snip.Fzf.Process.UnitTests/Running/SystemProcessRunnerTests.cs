using Snip.SideEffects;

namespace Snip.Fzf.Process.Running;

/// <summary>What <see cref="SystemProcessRunner"/> does without starting anything; Snip.Fzf.Process.IntegrationTests start real children.</summary>
[TestClass]
public sealed class SystemProcessRunnerTests
{
    public required TestContext TestContext { get; init; }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RunAsync_ProgramsRefused_StartsNothing(bool newProcessGroup)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-fzf-refused-");
        try
        {
            string marker = Path.Combine(directory.FullName, "ran");
            FzfCommandLine commandLine = OperatingSystem.IsWindows()
                ? new FzfCommandLine("cmd", [], $"/s/c \"echo x>\"{marker}\"\"", newProcessGroup)
                : new FzfCommandLine("sh", ["-c", "echo x >\"$0\"", marker], null, newProcessGroup);
            using SideEffectRefusalScope refusals = SideEffectGate.StartRefusing();

            FzfProcessResult result = await new SystemProcessRunner().RunAsync(new FzfProcessRequest(commandLine), TestContext.CancellationToken);

            Assert.IsNotNull(refusals.FirstRefusal);
            Assert.AreEqual(refusals.FirstRefusal, result.StartFailure);
            Assert.IsFalse(File.Exists(marker));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
