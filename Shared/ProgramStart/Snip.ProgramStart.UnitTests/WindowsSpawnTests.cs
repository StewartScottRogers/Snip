using System.Diagnostics;
using Snip.SideEffects;

namespace Snip.ProgramStart;

/// <summary>What is refused before anything starts; Snip.ProgramStart.IntegrationTests start real programs.</summary>
[TestClass]
public sealed class WindowsSpawnTests
{
    [TestMethod]
    public void Start_WhereProgramsAreRefused_ThrowsBeforeItStartsAnything()
    {
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();
        WindowsSpawnRequest request = new(@"C:\Windows\System32\cmd.exe", "\"cmd\" /c exit");

        Assert.ThrowsExactly<SideEffectRefusedException>(() => WindowsSpawn.Start(request));

        Assert.AreEqual(@"running 'C:\Windows\System32\cmd.exe' is not allowed here", scope.FirstRefusal);
    }

    [TestMethod]
    public void SpawnedProgramStart_WhereProgramsAreRefused_ThrowsBeforeItStartsAProcess()
    {
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => SpawnedProgram.Start(new PreparedStart(new ProcessStartInfo("/bin/touch"), null)));

        Assert.AreEqual("running '/bin/touch' is not allowed here", scope.FirstRefusal);
    }

    [TestMethod]
    [DataRow("cmd.exe", "\"cmd\"")]
    [DataRow(@"C:\b\tool.exe", "\"tool\" a\0b")]
    [DataRow("C:\\b\\to\0ol.exe", "\"tool\"")]
    public void Start_APathWithoutADirectoryOrATextWithANul_Throws(string path, string commandLine) =>
        Assert.ThrowsExactly<ArgumentException>(() => WindowsSpawn.Start(new WindowsSpawnRequest(path, commandLine)));
}
