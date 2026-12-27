using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Api;

/// <summary>The same refusal as on Linux and macOS, with the system and the working folder given, so that it is tested on every system.</summary>
[TestClass]
public sealed class SnipClientUnreadableNameRefusalTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task RunAsync_WorkingFolderThatIsNotUtf8_RunsNoCommandThatOpensByText()
    {
        SnipResult result = await ClientInAnUnreadableFolder().RunAsync(["view", "f"], cancellationToken: TestContext.CancellationToken);

        Assert.AreEqual(
            (SnipExitCodes.UsageError, string.Empty, "snip view: the working folder's path is not UTF-8, so the files of another folder could be taken for those in it; nothing was done." + Environment.NewLine),
            (result.ExitCode, result.StandardOutput, result.StandardError));
    }

    [TestMethod]
    [DataRow]
    [DataRow("--version")]
    [DataRow("nosuch", "f")]
    public async Task RunAsync_WhatIsNoCommandInSuchAFolder_AnswersAsElsewhere(params string[] args)
    {
        SnipResult result = await ClientInAnUnreadableFolder().RunAsync(args, cancellationToken: TestContext.CancellationToken);

        Assert.DoesNotContain("not UTF-8", result.StandardError);
    }

    private static SnipClient ClientInAnUnreadableFolder() =>
        new(CommandCatalogue.All) { Windows = false, WorkingDirectory = () => "/e/bad\uDCFF" };
}
