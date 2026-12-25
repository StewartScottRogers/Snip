using System.Text;
using Snip.Command.Abstractions;
using Snip.Eza.Listing;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza;

/// <summary>Names no file can have, and input that is no text, are reported with exit code 2 whatever the options.</summary>
[TestClass]
public sealed class EzaUnreadableNameTests
{
    [TestMethod]
    [DataRow("-1")]
    [DataRow("-l", "--no-time")]
    [DataRow("-R")]
    [DataRow("-T")]
    [DataRow("-l", "--git", "--git-repos", "--no-time")]
    [DataRow("-l", "-@", "--no-time")]
    [DataRow("-l", "--total-size", "--no-time")]
    [DataRow("-a")]
    [DataRow("-d")]
    [DataRow("-X")]
    [DataRow("--absolute=follow")]
    [DataRow("--code")]
    public void Run_NameWithNul_IsReportedAndTheRestListed(params string[] options)
    {
        using EzaFixture fixture = new();
        string good = fixture.PathOf("a.txt");
        string bad = good + "\0" + fixture.PathOf("big.bin") + "\0";
        (_, string listed, _) = fixture.Run([.. options, good]);
        string expectedError = $"{EzaPathText.Quote(bad, OperatingSystem.IsWindows())}: {new NulInPathException(OperatingSystem.IsWindows()).Message}\n";

        (int exitCode, string output, string error) = fixture.RunWithInput($"{bad}\n{good}\n", options);
        (int exitCodeOfArguments, string outputOfArguments, string errorOfArguments) = fixture.Run([.. options, bad, good]);

        Assert.AreEqual((2, listed, expectedError), (exitCode, output, error));
        Assert.AreEqual((2, listed, expectedError), (exitCodeOfArguments, outputOfArguments, errorOfArguments));
    }

    [TestMethod]
    public void Run_FileThatIsNotUtf8_IsLookedForByItsBytesAndNotAsTheFileBesideIt()
    {
        using EzaFixture fixture = new() { Windows = false, KeepArgumentBytes = arguments => [.. arguments.Select(argument => argument.Replace("f\uFFFD", "f\uDCFF", StringComparison.Ordinal))] };
        File.WriteAllText(fixture.PathOf("f\uFFFD"), string.Empty);
        (_, string listed, _) = fixture.Run("-1", fixture.PathOf("a.txt"));

        (int exitCode, string output, string error) = fixture.Run("-1", fixture.PathOf("f\uFFFD"), fixture.PathOf("a.txt"));

        Assert.AreEqual((2, listed), (exitCode, output));
        StringAssert.Contains(error, "f\\xFF\": ", StringComparison.Ordinal);
    }

    [TestMethod]
    public void Run_ArgumentsByTheirBytesThatDoNotParse_KeepsTheFilesDotNetGave()
    {
        using EzaFixture fixture = new();
        (int ExitCode, string Output, string Error) listed = fixture.Run("-1", fixture.PathOf("a.txt"));

        fixture.KeepArgumentBytes = _ => ["--nosuch"];

        Assert.AreEqual(0, listed.ExitCode);
        Assert.AreEqual(listed, fixture.Run("-1", fixture.PathOf("a.txt")));
    }

    [TestMethod]
    public void Run_StandardInputThatIsNotUtf8_ListsNothingAndSaysSo()
    {
        using EzaFixture fixture = new();
        byte[] names = [.. Encoding.UTF8.GetBytes(fixture.PathOf("a.txt") + "\n"), 0xFF, 0x0A];

        (int exitCode, string output, string error) = RunWithBytes(names);

        Assert.AreEqual((2, string.Empty, EzaStandardInputNames.NotUtf8Text), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_StandardInputInUtf8_IsReadFromItsBytes()
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("src", "\u00E9\uFFFD.txt");
        File.WriteAllText(path, string.Empty);

        (int exitCode, string output, string error) = RunWithBytes(Encoding.UTF8.GetBytes(fixture.PathOf("src") + "\n"));

        Assert.AreEqual((0, "main.rs\nsub\n\u00E9\uFFFD.txt\n", string.Empty), (exitCode, output, error));
    }

    private static (int ExitCode, string Output, string Error) RunWithBytes(byte[] input)
    {
        using StreamReader reader = new(new MemoryStream(input));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = new EzaCommand().Run(new SnipInvocation(["--stdin", "-1", "--color=never"], reader, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }
}
