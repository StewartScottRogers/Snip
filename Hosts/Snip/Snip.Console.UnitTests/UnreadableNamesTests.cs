using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Console;

[TestClass]
public sealed class UnreadableNamesTests
{
    private const char ByteFf = '\uDCFF';

    [TestMethod]
    [DataRow("csv")]
    [DataRow("data")]
    [DataRow("fuzzy")]
    [DataRow("json")]
    [DataRow("view")]
    public void Refusal_ArgumentThatIsNotUtf8_NamesTheCommandAndTheArgument(string command)
    {
        string? refusal = RefusalOf([command, "-x", "d/bad\uFFFD"], WithByteForEachReplacement, "/work");

        Assert.AreEqual($"snip {command}: argument 2 after '{command}' is not UTF-8, so the file whose name holds U+FFFD in its place could be taken for it; nothing was done.", refusal);
    }

    [TestMethod]
    public void Refusal_WorkingFolderThatIsNotUtf8_SaysSo() =>
        Assert.AreEqual(
            "snip view: the working folder's path is not UTF-8, so the files of another folder could be taken for those in it; nothing was done.",
            RefusalOf(["view", "f"], arguments => arguments, "/e/bad" + ByteFf));

    [TestMethod]
    [DataRow("disk")]
    [DataRow("find")]
    [DataRow("list")]
    [DataRow("search")]
    public void Refusal_CommandThatReadsByBytes_Runs(string command) =>
        Assert.IsNull(RefusalOf([command, "d/bad\uFFFD"], WithByteForEachReplacement, "/e/bad" + ByteFf));

    [TestMethod]
    [DataRow("csv")]
    [DataRow("disk")]
    [DataRow("list")]
    public void Refusal_ReplacementCharacterWhoseBytesCannotBeRead_Refuses(string command) =>
        Assert.AreEqual(
            $"snip {command}: an argument holds U+FFFD and the bytes of the command line cannot be read to tell whether it is really there; nothing was done.",
            RefusalOf([command, "d/bad\uFFFD"], arguments => arguments, "/work"));

    [TestMethod]
    public void Refusal_ReplacementCharacterThatIsReallyThere_Runs() =>
        Assert.IsNull(RefusalOf(["json", ".", "d/bad\uFFFD"], arguments => [.. arguments], "/work"));

    /// <summary>duff says itself what it leaves out, and no other word is a command whose files could be reached.</summary>
    [TestMethod]
    [DataRow("duplicates", "bad\uFFFD")]
    [DataRow("--version")]
    [DataRow("nosuch", "bad\uFFFD")]
    public void Refusal_WhatOpensNoFileThroughDotNet_Runs(params string[] args) =>
        Assert.IsNull(RefusalOf(args, WithByteForEachReplacement, "/e/bad" + ByteFf));

    [TestMethod]
    public void Refusal_NoArguments_Runs() => Assert.IsNull(RefusalOf([], WithByteForEachReplacement, "/work"));

    [TestMethod]
    public void Refusal_OnWindows_Runs() =>
        Assert.IsNull(UnreadableNames.Refusal(["view", "bad\uFFFD"], CommandCatalogue.All, windows: true, arguments => arguments, () => "C:/work"));

    [TestMethod]
    public void RefusalInThisProcess_CommandLineOfText_Runs() => Assert.IsNull(UnreadableNames.RefusalInThisProcess(["json", "."]));

    [TestMethod]
    public void RunUnlessRefused_Refused_WritesWhyAndRunsNothing()
    {
        using StringWriter error = new();

        int exitCode = Program.RunUnlessRefused("why", error, () => throw new AssertFailedException("The command ran."));

        Assert.AreEqual((SnipExitCodes.UsageError, "why" + Environment.NewLine), (exitCode, error.ToString()));
    }

    [TestMethod]
    public void RunUnlessRefused_NotRefused_RunsTheCommand()
    {
        using StringWriter error = new();

        Assert.AreEqual((7, string.Empty), (Program.RunUnlessRefused(null, error, () => 7), error.ToString()));
    }

    private static IReadOnlyList<string> WithByteForEachReplacement(IReadOnlyList<string> arguments) =>
        [.. arguments.Select(argument => argument.Replace('\uFFFD', ByteFf))];

    private static string? RefusalOf(string[] args, Func<IReadOnlyList<string>, IReadOnlyList<string>> keepBytes, string workingDirectory) =>
        UnreadableNames.Refusal(args, CommandCatalogue.All, windows: false, keepBytes, () => workingDirectory);
}
