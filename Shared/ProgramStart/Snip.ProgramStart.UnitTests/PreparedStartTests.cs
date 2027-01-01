namespace Snip.ProgramStart;

[TestClass]
public sealed class PreparedStartTests
{
    [TestMethod]
    public void Redirecting_AWindowsSpawn_SetsItsPipes()
    {
        PreparedStart start = new(null, new WindowsSpawnRequest(@"C:\b\tool.exe", "\"tool\""));

        WindowsSpawnRequest request = start.Redirecting(input: true, output: false, error: true).WithWindowsSpawn!;

        Assert.IsTrue(request.RedirectsInput && !request.RedirectsOutput && request.RedirectsError);
    }

    [TestMethod]
    public void Redirecting_AUnixSpawn_SetsItsPipes()
    {
        PreparedStart start = new(new UnixSpawnRequest("/b/tool", ["tool"], []), null);

        UnixSpawnRequest request = start.Redirecting(input: false, output: true, error: false).WithUnixSpawn!;

        Assert.IsTrue(!request.RedirectsInput && request.RedirectsOutput && !request.RedirectsError);
    }

    [TestMethod]
    public void WithVariable_AWindowsSpawn_KeepsTheEarlierOnes()
    {
        PreparedStart start = new(null, new WindowsSpawnRequest(@"C:\b\tool.exe", "\"tool\""));

        IReadOnlyDictionary<string, string> added = start.WithVariable("A", "1").WithVariable("B", "2").WithWindowsSpawn!.AddedVariables;

        Assert.AreEqual("1", added["A"]);
        Assert.AreEqual("2", added["B"]);
        Assert.IsEmpty(start.WithWindowsSpawn!.AddedVariables);
    }

    [TestMethod]
    public void WithVariable_AUnixSpawn_ReplacesTheOneOfTheNameOnly()
    {
        PreparedStart start = new(new UnixSpawnRequest("/b/tool", ["tool"], ["A=0", "AB=2"]), null);

        IReadOnlyList<string> variables = start.WithVariable("A", "1").WithUnixSpawn!.Environment;

        CollectionAssert.AreEqual(new[] { "AB=2", "A=1" }, variables.ToArray());
    }

    [TestMethod]
    public void WithStreams_EitherSpawn_SetsItsHandles()
    {
        System.Runtime.InteropServices.SafeHandle?[] streams = [null, null, null];

        PreparedStart windows = new PreparedStart(null, new WindowsSpawnRequest(@"C:\b\tool.exe", "tool")).WithStreams(streams);
        PreparedStart unix = new PreparedStart(new UnixSpawnRequest("/b/tool", ["tool"], []), null).WithStreams(streams);

        Assert.AreSame(streams, windows.WithWindowsSpawn!.Streams);
        Assert.AreSame(streams, unix.WithUnixSpawn!.Streams);
    }
}
