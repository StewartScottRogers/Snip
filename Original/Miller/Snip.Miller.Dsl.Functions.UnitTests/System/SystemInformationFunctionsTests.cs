namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SystemInformationFunctionsTests
{
    [TestMethod]
    public void Version_GivesThePinnedMillerVersionAsAString()
    {
        MillerValue result = new SystemCalls().Call("version");

        Assert.AreEqual(MillerValueKind.String, result.Kind);
        Assert.AreEqual("6.24.0", result.OutputText);
    }

    [TestMethod]
    public void Os_GivesTheRunnersOperatingSystemName()
    {
        SystemCalls calls = new();
        calls.Runner.OperatingSystemName = "linux";

        Assert.AreEqual("linux", calls.Call("os").OutputText);
    }

    [TestMethod]
    public void HostName_Known_GivesIt()
    {
        SystemCalls calls = new();
        calls.Runner.HostName = "build-host";

        MillerValue result = calls.Call("hostname");

        Assert.AreEqual(MillerValueKind.String, result.Kind);
        Assert.AreEqual("build-host", result.OutputText);
    }

    [TestMethod]
    public void HostName_Unknown_GivesError() =>
        Assert.AreSame(MillerValue.Error, new SystemCalls().Call("hostname"));

    [TestMethod]
    public void Next_InAPutProgram_GivesError() =>
        Assert.AreSame(MillerValue.Error, new SystemCalls().Call("next"));
}
