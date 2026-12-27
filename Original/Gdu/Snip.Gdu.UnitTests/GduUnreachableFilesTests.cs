namespace Snip.Gdu;

[TestClass]
public sealed class GduUnreachableFilesTests
{
    private const char ByteFf = '\uDCFF';

    private const string NotUtf8 = " is not UTF-8, so the one whose name holds U+FFFD in its place could be taken for it; nothing was done.";

    [TestMethod]
    [DataRow("--config-file", "-n", "--config-file", "bad\uFFFD")]
    [DataRow("--db", "-n", "--db", "bad\uFFFD")]
    [DataRow("--ignore-from", "-n", "-X", "bad\uFFFD")]
    [DataRow("--ignore-from-gitignore", "-n", "--ignore-from-gitignore=bad\uFFFD")]
    [DataRow("--input-file", "-n", "-f", "bad\uFFFD")]
    [DataRow("--log-file", "-n", "-l", "bad\uFFFD")]
    [DataRow("--output-file", "-npo", "bad\uFFFD")]
    public void Run_FileOptionThatIsNotUtf8_IsRefused(string option, params string[] arguments)
    {
        GduTestMachine machine = new() { KeepArgumentBytes = WithByteForEachReplacement };

        (int exitCode, string output, string error) = machine.Run([.. arguments, "t"]);

        Assert.AreEqual((2, string.Empty, $"snip disk: the file of {option}{NotUtf8}{Environment.NewLine}"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow("--config-file", "-n", "--config-file", "c.yaml")]
    [DataRow("--output-file", "-npo", "out")]
    [DataRow("--input-file", "-n", "-f", "in.json")]
    public void Run_RelativeFileInAFolderThatIsNotUtf8_IsRefused(string option, params string[] arguments)
    {
        GduTestMachine machine = new() { WorkingDirectory = () => "/e/bad" + ByteFf };

        (int exitCode, string output, string error) = machine.Run([.. arguments, "/work/t"]);

        Assert.AreEqual(
            (2, string.Empty, $"snip disk: {option} names a file from a working folder whose path is not UTF-8, so one of another folder could be taken for it; nothing was done.{Environment.NewLine}"),
            (exitCode, output, error));
    }

    [TestMethod]
    public void Run_RelativeFileNamedByAConfigFileInAFolderThatIsNotUtf8_IsRefused()
    {
        GduTestMachine machine = new() { WorkingDirectory = () => "/e/bad" + ByteFf };
        machine.ConfigFiles.Files["/etc/c.yaml"] = "output-file: out\n";

        (int exitCode, string output, string error) = machine.Run("-np", "--config-file", "/etc/c.yaml", "t");

        Assert.AreEqual((2, string.Empty), (exitCode, output));
        StringAssert.StartsWith(error, "snip disk: --output-file names a file from a working folder");
    }

    [TestMethod]
    [DataRow("-np", "t")]
    [DataRow("-npo", "-", "t")]
    public void Run_NoRelativeFileInAFolderThatIsNotUtf8_Runs(params string[] arguments)
    {
        GduTestMachine machine = new() { WorkingDirectory = () => "/e/bad" + ByteFf };

        Assert.AreEqual(0, machine.Run(arguments).ExitCode);
    }

    [TestMethod]
    public void NoConfigFiles_AnyPath_HasNoFile()
    {
        GduUnreachableFiles.NoConfigFiles files = new();

        Assert.AreEqual((null, false, true), (files.HomeDirectory(out _), files.FileExists("/etc/gdu.yaml"), files.ReadFile("c.yaml").NotFound));
    }

    private static IReadOnlyList<string> WithByteForEachReplacement(IReadOnlyList<string> arguments) =>
        [.. arguments.Select(argument => argument.Replace('\uFFFD', ByteFf))];
}
