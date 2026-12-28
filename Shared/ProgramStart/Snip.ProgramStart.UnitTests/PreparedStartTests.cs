using System.Diagnostics;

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
    public void Redirecting_AProcessStart_SetsItsPipesWithoutTheShell()
    {
        PreparedStart start = new(new ProcessStartInfo("/b/tool") { UseShellExecute = true }, null);

        ProcessStartInfo info = start.Redirecting(input: false, output: true, error: false).WithProcess!;

        Assert.IsTrue(!info.UseShellExecute && !info.RedirectStandardInput && info.RedirectStandardOutput && !info.RedirectStandardError);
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
    public void WithVariable_AProcessStart_SetsItInItsEnvironment()
    {
        PreparedStart start = new(new ProcessStartInfo("/b/tool"), null);

        Assert.AreEqual("1", start.WithVariable("A", "1").WithProcess!.Environment["A"]);
    }
}
