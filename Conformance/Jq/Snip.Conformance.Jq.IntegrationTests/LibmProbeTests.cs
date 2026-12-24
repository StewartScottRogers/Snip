using System.Diagnostics;

namespace Snip.Conformance.Jq;

/// <summary>Prints the runner's processor and C library for BL-807. It fails on purpose, since only a failed test's output is shown.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class LibmProbeTests
{
    private const string Script = """
        grep -m1 'model name' /proc/cpuinfo; grep -m1 '^flags' /proc/cpuinfo | tr ' ' '\n' | grep -x -E 'fma|avx2|avx512f' | tr '\n' ' '; echo
        ldd --version | head -1
        dpkg-query -W -f '${Package} ${Version} ${Architecture}\n' libc6
        grep -A12 '^Package: libc6$' /var/lib/dpkg/status | grep -i -E 'variant|^Version'
        apt-config dump | grep -i variant
        sha256sum "$(readlink -f /lib/x86_64-linux-gnu/libm.so.6)"
        ls /lib/x86_64-linux-gnu/glibc-hwcaps 2>/dev/null
        echo "jq: $("$JQ" -n -c '[3|cbrt,j1,y0,y1]')"
        """;

    /// <summary>Gets or sets the context of the running test.</summary>
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    public async Task Runner_CLibrary_IsPrinted()
    {
        ProcessStartInfo start = new("bash") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add(Script);
        start.Environment["JQ"] = UpstreamEnvironment.Find("jq", Environment.GetEnvironmentVariable);
        using Process process = Process.Start(start)!;
        string output = await process.StandardOutput.ReadToEndAsync(TestContext.CancellationToken);
        await process.WaitForExitAsync(TestContext.CancellationToken);
        Assert.Fail($"BL-807 probe{Environment.NewLine}{output}System.Math.Cbrt(3): {Math.Cbrt(3):R}");
    }
}
