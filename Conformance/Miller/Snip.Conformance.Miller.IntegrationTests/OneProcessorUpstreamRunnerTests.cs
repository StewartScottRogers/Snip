using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>Tests that <see cref="OneProcessorUpstreamRunner" /> gives the upstream, and only the upstream, one processor.</summary>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public sealed class OneProcessorUpstreamRunnerTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    public async Task RunAsync_OnLinux_TheUpstreamSeesOneProcessor()
    {
        OneProcessorUpstreamRunner runner = new("/usr/bin/nproc", new ChildProcessRunner());

        ProcessResult result = await runner.RunAsync(new ProcessCommand("/usr/bin/nproc", [], Path.GetTempPath()), this.TestContext.CancellationToken);

        Assert.AreEqual("1\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
    }

    [TestMethod]
    [DataRow("1500\n")]
    [DataRow("i=1\ni=2\n500:500:seqgen\n")]
    public void IsOtherBatchCount_ACountOfAnotherBatch_IsTrue(string output) => Assert.IsTrue(MillerComparer.IsOtherBatchCount(output));

    [TestMethod]
    [DataRow("")]
    [DataRow("i=1\ni=2\n")]
    [DataRow("i=1\n1000\n")]
    [DataRow("1000:1000:seqgen\n")]
    [DataRow("1499\n")]
    public void IsOtherBatchCount_AnyOtherOutput_IsFalse(string output) => Assert.IsFalse(MillerComparer.IsOtherBatchCount(output));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    public async Task RunAsync_OnWindows_OneProcessorWhileTheUpstreamStartsAlone()
    {
        AffinityRecordingRunner recorder = new();
        OneProcessorUpstreamRunner runner = new("upstream", recorder);
        using Process self = Process.GetCurrentProcess();
        nint before = self.ProcessorAffinity;

        await runner.RunAsync(new ProcessCommand("upstream", [], "."), this.TestContext.CancellationToken);
        await runner.RunAsync(new ProcessCommand("snip", [], "."), this.TestContext.CancellationToken);

        self.Refresh();
        Assert.AreEqual(before, self.ProcessorAffinity);
        CollectionAssert.AreEqual(new[] { before & -before, before }, recorder.Affinities);
    }

    private sealed class AffinityRecordingRunner : IProcessRunner
    {
        public List<nint> Affinities { get; } = [];

        public Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
        {
            if (OperatingSystem.IsWindows())
            {
                using Process self = Process.GetCurrentProcess();
                this.Affinities.Add(self.ProcessorAffinity);
            }

            return Task.FromResult(new ProcessResult(0, Array.Empty<byte>(), Array.Empty<byte>()));
        }
    }
}
