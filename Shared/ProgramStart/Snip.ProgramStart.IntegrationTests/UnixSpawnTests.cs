using System.Collections;
using System.IO.Pipes;
using System.Text;
using Snip.SideEffects;

namespace Snip.ProgramStart;

[TestClass]
[TestCategory("Integration")]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class UnixSpawnTests
{
    private static readonly string[] Variables =
        [.. Environment.GetEnvironmentVariables().Cast<DictionaryEntry>().Select(variable => $"{variable.Key}={variable.Value}")];

    [TestMethod]
    public void Start_GivesTheProgramTheNameAskedFor_NotItsPath()
    {
        string output = OutputOf("/bin/sh", ["another name", "-c", "printf %s \"$0\""]);

        Assert.AreEqual("another name", output);
    }

    [TestMethod]
    public void Start_InAWorkingDirectory_RunsThereAndPassesArgumentsAsTheyAre()
    {
        string output = OutputOf("/bin/sh", ["sh", "-c", "pwd; printf %s \"$1\"", "-", "a b;\"c\""], directory: "/usr");

        Assert.AreEqual("/usr\na b;\"c\"", output);
    }

    [TestMethod]
    public void Start_WithAByteThatIsNotUtf8_GivesTheProgramThatByte()
    {
        string output = OutputOf("/bin/sh", ["sh", "-c", "printf %s \"$1\" | od -An -tx1 | tr -d ' \\n'", "-", "a\udcff"]);

        Assert.AreEqual("61ff", output);
    }

    [TestMethod]
    public void Start_LeadingANewProcessGroup_GivesItsOwnIdToTheGroup()
    {
        string output = OutputOf("/bin/sh", ["sh", "-c", "ps -o pgid= -p $$; echo $$"], leadsGroup: true);

        string[] lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.AreEqual(lines[1], lines[0]);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    public void Start_WithNullStreams_GivesDevNullForAllThree()
    {
        string report = Path.Join(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            UnixSpawnRequest request = new("/bin/sh", ["sh", "-c", "readlink /proc/$$/fd/0 /proc/$$/fd/2 >\"$1\"; echo done >>\"$1\"", "-", report], Variables)
            {
                StreamsAreNullDevice = true,
                BlocksNoSignal = true,
            };

            Assert.AreEqual(0, UnixSpawn.Start(request, out _));

            Assert.IsTrue(SpinWait.SpinUntil(() => File.Exists(report) && File.ReadAllText(report).EndsWith("done\n", StringComparison.Ordinal), TimeSpan.FromSeconds(30)));
            Assert.AreEqual("/dev/null\n/dev/null\ndone\n", File.ReadAllText(report));
        }
        finally
        {
            File.Delete(report);
        }
    }

    [TestMethod]
    public void Start_OfAMissingFile_GivesTheSystemsErrorNumber()
    {
        int error = UnixSpawn.Start(new UnixSpawnRequest("/nowhere/at/all", ["all"], Variables), out int processId);

        Assert.AreEqual(2, error);
        Assert.AreEqual(0, processId);
    }

    [TestMethod]
    public void Start_WhereProgramsAreRefused_LeavesNothingBehind()
    {
        string made = Path.Join(Path.GetTempPath(), Path.GetRandomFileName());
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => UnixSpawn.Start(new UnixSpawnRequest("/bin/sh", ["sh", "-c", ": >\"$1\"", "-", made], Variables), out _));

        Assert.IsFalse(File.Exists(made));
    }

    private static string OutputOf(string path, string[] arguments, string? directory = null, bool leadsGroup = false)
    {
        using AnonymousPipeServerStream output = new(PipeDirection.In, HandleInheritability.None);
        UnixSpawnRequest request = new(path, arguments, Variables)
        {
            Streams = [null, output.ClientSafePipeHandle],
            WorkingDirectory = directory,
            LeadsNewProcessGroup = leadsGroup,
        };
        Assert.AreEqual(0, UnixSpawn.Start(request, out _));
        output.DisposeLocalCopyOfClientHandle();
        using StreamReader reader = new(output, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
