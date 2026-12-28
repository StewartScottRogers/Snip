using System.Text;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// Starts real child processes through <see cref="SystemChildProcessStarter"/>. git is the program run, because
/// every machine that builds Snip has it, on Windows, Linux and macOS alike, and it answers the same bytes on each.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class SystemChildProcessStarterTests
{
    private const string MissingProgram = "snip-no-such-program-7c2b";

    // git hash-object of the five bytes "hello", measured with git 2.x; the same on every platform.
    private const string HelloBlobHash = "b6fc4c620b67d95f953a5c1c1230aaab5db5a1b0";

    private const int GitUnknownOptionExitCode = 129;

    // Found first, as every caller does: on Windows the starter itself searches no PATH.
    private static readonly string Git = ExecutableResolver.ForCurrentProcess().Resolve("git").Program!;

    private string temporaryDirectory = null!;

    [TestInitialize]
    public void CreateTemporaryDirectory()
    {
        temporaryDirectory = Directory.CreateTempSubdirectory("snip-rg-child-").FullName;
    }

    [TestCleanup]
    public void DeleteTemporaryDirectory()
    {
        Directory.Delete(temporaryDirectory, recursive: true);
    }

    [TestMethod]
    public void Start_ProgramWritesStandardOutput_OutputIsReadAndExitCodeIsZero()
    {
        SystemChildProcessStarter starter = new();

        using IChildProcess process = starter.Start(new ChildProcessCommand(Git, ["--version"], null));
        string output = ReadAllText(process.StandardOutput);
        int exitCode = process.CloseOutputAndWaitForExit();

        StringAssert.StartsWith(output, "git version ");
        Assert.AreEqual(0, exitCode);
        Assert.IsEmpty(process.ReadStandardError());
    }

    [TestMethod]
    public void Start_CommandGivesStandardInputPath_ProgramReadsThatFileOnItsStandardInput()
    {
        string inputPath = Path.Combine(temporaryDirectory, "input.txt");
        File.WriteAllBytes(inputPath, "hello"u8.ToArray());
        SystemChildProcessStarter starter = new();

        using IChildProcess process = starter.Start(new ChildProcessCommand(Git, ["hash-object", "--stdin"], inputPath));
        string output = ReadAllText(process.StandardOutput);
        int exitCode = process.CloseOutputAndWaitForExit();

        Assert.AreEqual(HelloBlobHash, output.TrimEnd());
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Start_ProgramFails_ExitCodeAndStandardErrorComeBack()
    {
        SystemChildProcessStarter starter = new();

        using IChildProcess process = starter.Start(new ChildProcessCommand(Git, ["--no-such-option"], null));
        string output = ReadAllText(process.StandardOutput);
        int exitCode = process.CloseOutputAndWaitForExit();
        string error = Encoding.UTF8.GetString(process.ReadStandardError());

        Assert.AreEqual(GitUnknownOptionExitCode, exitCode);
        StringAssert.Contains(error, "unknown option: --no-such-option");
        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    public void Start_ProgramDoesNotExist_ThrowsChildProcessStartExceptionEndingWithOsError2()
    {
        SystemChildProcessStarter starter = new();

        ChildProcessStartException exception = Assert.ThrowsExactly<ChildProcessStartException>(
            () => starter.Start(new ChildProcessCommand(MissingProgram, [], null)));

        StringAssert.EndsWith(exception.Message, " (os error 2)");
    }

    // As rg 16.0.0 answers for a --pre in a configuration file (measured); the system gives the code, by what of the path there is.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("probe.exe\" x", 123)]
    [DataRow("none\\probe.exe\" x", 3)]
    public void Start_QuoteInTheProgramsPath_StartsNothingAndGivesTheSystemsError(string name, int error)
    {
        string program = Path.Combine(temporaryDirectory, name);

        ChildProcessStartException exception = Assert.ThrowsExactly<ChildProcessStartException>(
            () => new SystemChildProcessStarter().Start(new ChildProcessCommand(program, [], null)));

        StringAssert.EndsWith(exception.Message, $" (os error {error})");
    }

    private static string ReadAllText(Stream stream)
    {
        using MemoryStream buffer = new();
        stream.CopyTo(buffer);
        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
