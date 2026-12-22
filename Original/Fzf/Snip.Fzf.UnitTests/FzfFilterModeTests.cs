using System.Text;
using Snip.Command.Abstractions;
using Snip.Fzf.Options;

namespace Snip.Fzf;

/// <summary>
/// Records that are not valid UTF-8, each row measured with fzf 0.76.0 on Windows or Linux. fzf prints the record as it was
/// read only under <c>--with-nth</c>; without it, and for <c>--accept-nth</c>, each invalid byte is printed as U+FFFD.
/// </summary>
[TestClass]
public sealed class FzfFilterModeTests
{
    private const string Replacement = "\uFFFD";

    [TestMethod]
    [DataRow("FF3A620A", "FF3A620A", "", "--with-nth={1}x")]
    [DataRow("FF3A620A", "FF3A620A", "", "--with-nth=1")]
    [DataRow("FF3A620A", "FF3A620A", "b", "--with-nth=2")]
    [DataRow("78E2823A620A", "78E2823A620A", "b", "--with-nth=2")]
    [DataRow("FF3A620063FE0A00", "FF3A620063FE0A00", "", "--with-nth=1..", "--read0", "--print0")]
    [DataRow("FF1B5B33316D7A1B5B306D3A620A", "FF7A3A620A", "b", "--with-nth=2", "--ansi")]
    [DataRow("61E282083A620A", "61E23A620A", "b", "--with-nth=2", "--ansi")]
    [DataRow("61F09F98800862FF0A", "6162FF0A", "b", "--with-nth=1..", "--ansi")]
    [DataRow("611BF09F988062FF0A", "6162FF0A", "b", "--with-nth=1..", "--ansi")]
    [DataRow("611BFF620A", "61620A", "b", "--with-nth=1..", "--ansi")]
    public async Task RunAsync_WithNth_PrintsTheBytesAsRead(string input, string expected, string query, params string[] options) =>
        Assert.AreEqual(expected, await FilterBytesAsync(input, query, options));

    [TestMethod]
    [DataRow("FF3A620A", "EFBFBD3A620A", "b")]
    [DataRow("78E2823A620A", "78EFBFBDEFBFBD3A620A", "b")]
    [DataRow("FF3A620063FE0A00", "EFBFBD3A620063EFBFBD0A00", "", "--read0", "--print0")]
    [DataRow("FF1B5B33316D7A1B5B306D3A620A", "EFBFBD7A3A620A", "b", "--ansi")]
    [DataRow("61F09F988008620A", "61620A", "b", "--ansi")]
    [DataRow("FF3A620A", "EFBFBD0A", "", "--accept-nth=1")]
    [DataRow("FF3A620A", "EFBFBD780A", "", "--accept-nth={1}x")]
    [DataRow("78FF3A620A", "78EFBFBD0A", "b", "--with-nth=2", "--accept-nth=1")]
    [DataRow("78FF3A620A", "78EFBFBD620A", "b", "--with-nth=2", "--accept-nth={1}{2}")]
    public async Task RunAsync_WithoutWithNthOrWithAcceptNth_PrintsAReplacementCharacterPerInvalidByte(string input, string expected, string query, params string[] options) =>
        Assert.AreEqual(expected, await FilterBytesAsync(input, query, options));

    /// <summary>The query sees each invalid byte as one U+FFFD, and each counts in the length that ranks the matches.</summary>
    [TestMethod]
    [DataRow("78FF3A620A", "78FF3A620A", Replacement, "--with-nth=1")]
    [DataRow("78E2823A620A", "78E2823A620A", "'" + Replacement + Replacement, "--with-nth=1")]
    [DataRow("E282620A7A7A7A620A7A620A", "EFBFBDEFBFBD620A7A620A7A7A7A620A", "b", "--tiebreak=length")]
    public async Task RunAsync_InvalidBytes_AreMatchedAsReplacementCharacters(string input, string expected, string query, params string[] options) =>
        Assert.AreEqual(expected, await FilterBytesAsync(input, query, options));

    /// <summary>A host that gives text, as Snip.Api and Snip.Mcp do, gets text.</summary>
    [TestMethod]
    public async Task RunAsync_TextReaderAndWriter_FiltersTheText()
    {
        using StringReader input = new("\u00E9a\nb\n");
        using StringWriter output = new();

        int exitCode = await FzfFilterMode.RunAsync(OptionsOf("a", []), new SnipInvocation([], input, output, TextWriter.Null, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\u00E9a\n", output.ToString());
    }

    private static async Task<string> FilterBytesAsync(string input, string query, string[] options)
    {
        using MemoryStream printed = new();
        using StreamReader reader = new(new MemoryStream(Convert.FromHexString(input)), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
        await using StreamWriter writer = new(printed, new UTF8Encoding(false));

        await FzfFilterMode.RunAsync(OptionsOf(query, options), new SnipInvocation([], reader, writer, TextWriter.Null, CancellationToken.None));

        return Convert.ToHexString(printed.ToArray());
    }

    private static FzfOptions OptionsOf(string query, string[] options)
    {
        FzfOptionsParseResult parsed = FzfOptionsParser.Parse(["-f", query, "-d", ":", .. options], static _ => null, static path => throw new AssertFailedException(path));
        Assert.IsNull(parsed.ErrorMessage);
        return parsed.Options!;
    }
}
