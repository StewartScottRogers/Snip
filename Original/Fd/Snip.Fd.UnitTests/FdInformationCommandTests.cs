using Snip.Command.Abstractions;
using Snip.Fd.Help;
using Snip.Fd.Options;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary><c>snip find</c> asked for its help or version: it prints the text and searches nothing.</summary>
[TestClass]
public sealed class FdInformationCommandTests
{
    [TestMethod]
    [DataRow(FdInformation.LongHelp, "--help")]
    [DataRow(FdInformation.ShortHelp, "-h")]
    [DataRow(FdInformation.Version, "--version")]
    [DataRow(FdInformation.Version, "-V")]
    [DataRow(FdInformation.LongHelp, "x", ".", "-x", "snip-no-such-program", ";", "--help")]
    [DataRow(FdInformation.LongHelp, "--help", "-x", "snip-no-such-program")]
    public void Run_InformationOption_PrintsTheTextWithoutSearchingOrRunningAnything(FdInformation information, params string[] arguments)
    {
        FdInformationTexts texts = new("fd", unix: true, _ => null, () => false, () => null);
        FdSearch search = new(
            new DiskWalkFileSystem(listsAsRust: true),
            new DiskIgnoreFileSystem(),
            NoGlobalIgnoreFiles.Create(),
            FdEntryInspector.ForCurrentPlatform,
            TimeProvider.System);
        FdCommand command = new(search, () => throw new InvalidOperationException("The working directory was read."), texts);
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(texts.For(information), output.ToString());
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void Run_HelpThatCannotBeWritten_ExitsWithZeroInSilence()
    {
        using StringWriter error = new();
        using FullDiskWriter output = new();

        int exitCode = new FdCommand().Run(new SnipInvocation(["--help"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void AiHelp_NamesEveryOptionOfFdsHelpThatIsNotPorted()
    {
        string help = new FdCommand().AiHelp;
        string unported = help[help.IndexOf("Not yet ported", StringComparison.Ordinal)..help.IndexOf("Exit codes:", StringComparison.Ordinal)];

        foreach (string name in FdHelpContent.Options.SelectMany(option => new[] { option.Short, option.Long }).Where(name => name.Length > 0))
        {
            bool isUnported = FdCommandLineParser.Parse([name], "fd").ErrorText.Contains("is not yet ported from fd", StringComparison.Ordinal);

            Assert.AreEqual(isUnported, unported.Contains($"`{name}`", StringComparison.Ordinal), name);
        }
    }

    /// <summary>Refuses every write, as a file on a full disk does.</summary>
    private sealed class FullDiskWriter : StringWriter
    {
        public override void Write(string? value) => throw new IOException("No space left on device");
    }
}
