using Snip.Cancellation;

namespace Snip.Jq;

[TestClass]
public sealed class JqSystemTests
{
    [TestMethod]
    [DataRow(false, "/h", null, null, null, "/h")]
    [DataRow(false, null, "C:\\u", null, null, null)]
    [DataRow(true, "/h", "C:\\u", null, null, "/h")]
    [DataRow(true, null, "C:\\u", "C:", "\\p", "C:\\u")]
    [DataRow(true, null, null, "C:", "\\p", "C:\\p")]
    [DataRow(true, null, null, null, "\\p", "\\p")]
    [DataRow(true, null, null, "C:", null, null)]
    public void Home_FollowsJqsGetHome(bool windows, string? home, string? profile, string? drive, string? path, string? expected)
    {
        Dictionary<string, string> environment = [];
        Add(environment, "HOME", home);
        Add(environment, "USERPROFILE", profile);
        Add(environment, "HOMEDRIVE", drive);
        Add(environment, "HOMEPATH", path);

        JqSystem system = JqRunner.System(new FakeJqFiles(), windows, environment);

        Assert.AreEqual(expected, system.Home);
    }

    [TestMethod]
    public void ForOneRun_ReadsThisProcess()
    {
        using CancellableCalls calls = new(CancellationToken.None);

        JqSystem system = JqSystem.ForOneRun(calls);

        Assert.AreEqual(OperatingSystem.IsWindows(), system.Windows);
        Assert.AreEqual(Environment.GetEnvironmentVariable("PATH"), system.ReadVariable("PATH"));
        Assert.IsTrue(system.ReadEnvironment().Any(variable => variable.Key == "PATH" || variable.Key == "Path"));
        Assert.AreSame(TimeProvider.System, system.Clock);
        Assert.IsFalse(string.IsNullOrEmpty(system.RuntimeIdentifier));
        Assert.AreEqual(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), system.JqOrigin);
        Assert.IsInstanceOfType<JqDiskFiles>(system.Files);
        Assert.IsNotNull(system.ReadZoneFile);
    }

    private static void Add(Dictionary<string, string> environment, string name, string? value)
    {
        if (value is not null)
        {
            environment[name] = value;
        }
    }
}
