using Snip.Command.Abstractions;
using Snip.Fd.Filters;

namespace Snip.Fd;

[TestClass]
public sealed class FdRegexSizeRefusalTests
{
    // Measured with the pinned fd 10.5.2 on Windows, which exits 1 with these bytes on standard error.
    private const string TooLarge =
        "[fd error]: Compiled regex exceeds size limit of 10485760 bytes.\n\n" + FdRegexErrorText.Note + "\n";

    [TestMethod]
    [DataRow("\\w{215}")]
    [DataRow("\\w{500}{5}")]
    [DataRow("((a{1000}){1000}){1000}")]
    public void Run_APatternPastTheSizeLimit_WritesFdsRefusalAndExitsOne(string pattern)
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exit = new FdCommand().Run(new SnipInvocation([pattern], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(1, exit);
        Assert.AreEqual(TooLarge, error.ToString());
        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    public void Describe_ASizeRefusal_AddsFdsNote() =>
        Assert.AreEqual(TooLarge, FdRegexErrorText.Describe(Assert.ThrowsExactly<RegexSizeException>(
            () => NamePattern.Create("\\w{215}", PatternSyntax.Regex, CaseMode.Smart))));
}
