using System.Text;

namespace Snip.Fzf.Process.Running;

[TestClass]
public sealed class FzfWindowsStartTests
{
    private const string Found = @"D:\a bin\sh.exe";

    [TestMethod]
    public void For_AShell_GivesItsNameAsGivenAndEachArgumentAsGoWritesIt()
    {
        FzfProcessRequest request = new(FzfCommandLine.Of("sh", "-c", "a\"&b"));

        Assert.AreEqual("sh -c a\\\"&b", FzfWindowsStart.For(request, Found).CommandLine);
        Assert.AreEqual(Found, FzfWindowsStart.For(request, Found).Path);
    }

    [TestMethod]
    public void For_Cmd_GivesFzfsLineAloneWithNoName()
    {
        FzfProcessRequest request = new(new FzfCommandLine("cmd", [], "/s/c \"a\"&b c\"", false));

        Assert.AreEqual("/s/c \"a\"&b c\"", FzfWindowsStart.For(request, Found).CommandLine);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void For_AProcessGroup_AsksForIt(bool newProcessGroup)
    {
        FzfProcessRequest request = new(new FzfCommandLine("sh", [], null, newProcessGroup));

        Assert.AreEqual(newProcessGroup, FzfWindowsStart.For(request, Found).LeadsNewProcessGroup);
    }

    [TestMethod]
    public void For_AVariableSetTwiceInAnyCase_KeepsTheLater()
    {
        FzfProcessRequest request = new(FzfCommandLine.Of("sh")) { Environment = [new("FZF_A", "1"), new("fzf_a", "2")] };

        Assert.AreEqual("2", FzfWindowsStart.For(request, Found).AddedVariables.Single().Value);
    }

    [TestMethod]
    [DataRow(FzfInputMode.None, FzfOutputMode.Capture, true)]
    [DataRow(FzfInputMode.Bytes, FzfOutputMode.Stream, true)]
    [DataRow(FzfInputMode.Inherit, FzfOutputMode.Inherit, false)]
    [DataRow(FzfInputMode.Terminal, FzfOutputMode.InheritOrTerminal, false)]
    public void For_TheStreamModes_RedirectsWhatIsNotPassedOn(FzfInputMode input, FzfOutputMode output, bool redirects)
    {
        FzfProcessRequest request = new(FzfCommandLine.Of("sh"))
        {
            StandardInputMode = input,
            StandardInput = Encoding.UTF8.GetBytes("x"),
            StandardOutput = output,
            StandardError = output,
        };

        Snip.ProgramStart.WindowsSpawnRequest start = FzfWindowsStart.For(request, Found);

        Assert.AreEqual(redirects, start.RedirectsInput);
        Assert.AreEqual(redirects, start.RedirectsOutput);
        Assert.AreEqual(redirects, start.RedirectsError);
    }
}
