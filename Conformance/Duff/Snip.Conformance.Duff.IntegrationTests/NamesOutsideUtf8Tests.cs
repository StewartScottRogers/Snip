using System.Text;

namespace Snip.Conformance.Duff;

/// <summary>
/// Runs <c>snip duplicates</c> on Linux where a file or folder named <c>bad</c> and the byte FF lies beside one named <c>bad</c> and U+FFFD,
/// which .NET takes the first for. No file is reported under the other's name; the first is left out with a warning (ADR-0447). duff 0.5.2
/// lists both by their bytes, so there is nothing to compare byte for byte.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class NamesOutsideUtf8Tests
{
    private const string NotUnicode = "is a name that is not valid Unicode; skipping\n";
    private const string MayBeAnother = "is a name that may stand for another file's, because it holds U+FFFD; skipping\n";

    // $1 is the folder to work in; snip runs snip duplicates with no cluster header.
    private const string Prologue =
        "cd \"$1\" && bad=$(printf 'bad\\377') && like=$(printf 'bad\\357\\277\\275') && mkdir d && " +
        "snip() { \"$SNIP_TEST_PROGRAM\" duplicates -f '' \"$@\"; } && ";

    private const string FilesOfDifferentText = "printf 1111 > \"d/$bad\"; printf 2222 > \"d/$like\"; ";
    private const string FilesOfOneText = "printf same > \"d/$bad\"; printf same > \"d/$like\"; ";
    private const string Folders = "mkdir \"d/$bad\" \"d/$like\"; printf 1111 > \"d/$bad/f\"; printf 2222 > \"d/$like/f\"; ";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(FilesOfDifferentText)]
    [DataRow(Folders)]
    public async Task Walk_LookalikesOfDifferentText_AreNoDuplicates(string files)
    {
        foreach (string options in new[] { "-r", "-re", "-rt", "-r0", "-rp" })
        {
            await AssertRunsAsync(files + $"snip {options} d", string.Empty, $"duff: d/bad\\xFF {NotUnicode}");
        }
    }

    [TestMethod]
    [DataRow(FilesOfDifferentText, "")]
    [DataRow(FilesOfOneText, "")]
    [DataRow(Folders, "/f")]
    public async Task GivenNames_Lookalikes_AreBothLeftOut(string files, string end)
    {
        string warning = $"duff: d/bad\uFFFD{end} {MayBeAnother}";
        string names = $"\"d/$bad{end}\" \"d/$like{end}\"";

        await AssertRunsAsync($"{files}snip {names}", string.Empty, warning + warning);
        await AssertRunsAsync($"{files}printf '%s\\n' {names} | snip", string.Empty, warning + warning);
        await AssertRunsAsync($"{files}printf '%s\\0' {names} | snip -0", string.Empty, warning + warning);
        await AssertRunsAsync($"{files}snip -q -e {names}", string.Empty, string.Empty);
    }

    [TestMethod]
    [DataRow("$bad")]
    [DataRow("$like")]
    public async Task GivenFolder_IsLeftOutWhichOfTheTwoItIs(string folder) =>
        await AssertRunsAsync($"{Folders}snip -r \"d/{folder}\" \"d/{folder}\"", string.Empty, string.Concat(Enumerable.Repeat($"duff: d/bad\uFFFD {MayBeAnother}", 2)));

    // The third copy is in a folder walked first or last, so that the order does not rest on the file system.
    [TestMethod]
    [DataRow("ok d", "d/bad\uFFFD\n")]
    [DataRow("d ok", "ok\n")]
    public async Task Walk_LookalikesAndACopy_NamesOnlyTheFileItMeans(string operands, string excess)
    {
        const string Files = FilesOfOneText + "printf same > ok; ";
        string warning = $"duff: d/bad\\xFF {NotUnicode}";

        await AssertRunsAsync($"{Files}snip -re {operands}", excess, warning);
        await AssertRunsAsync($"{Files}printf same > \"d/$bad\"; printf else > \"d/$like\"; snip -re {operands}", string.Empty, warning);
    }

    // A relative name is opened below the folder itself, not below the one its path reads as.
    [TestMethod]
    public async Task WorkingFolderNotUtf8_ItsOwnFilesAreRead()
    {
        const string Files = Folders + "printf 1111 > \"d/$bad/g\"; printf 3333 > \"d/$like/g\"; ";

        await AssertRunsAsync($"{Files}cd \"d/$bad\"; snip -t f g; snip f g", "f\ng\nf\ng\n", string.Empty);
        await AssertRunsAsync($"{Files}printf 1111 > \"d/$like/g\"; printf 1111 > \"d/$like/f\"; printf 4444 > \"d/$bad/g\"; cd \"d/$bad\"; snip f g", string.Empty, string.Empty);
    }

    // The link is printed under its own name, and read as what it leads to.
    [TestMethod]
    public async Task LinkToALookalike_IsReadAsItsOwnTarget()
    {
        const string Files = FilesOfDifferentText + "ln -s \"d/$bad\" link; printf 1111 > one; printf 2222 > two; ";

        await AssertRunsAsync($"{Files}snip -H link two one", "link\none\n", string.Empty);
    }

    private async Task AssertRunsAsync(string script, string expectedOutput, string expectedError)
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-duff-");
        try
        {
            ProcessCommand command = new("/bin/sh", ["-c", Prologue + script, "sh", temporary.FullName], temporary.FullName)
            {
                Environment = new Dictionary<string, string?> { ["SNIP_TEST_PROGRAM"] = Path.Combine(AppContext.BaseDirectory, "snip") },
            };
            ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);

            Assert.AreEqual(expectedOutput, Encoding.UTF8.GetString(result.StandardOutput.Span), script);
            Assert.AreEqual(expectedError, Encoding.UTF8.GetString(result.StandardError.Span), script);
            Assert.AreEqual(0, result.ExitCode, script);
        }
        finally
        {
            // rm, because .NET cannot delete a file whose name it cannot read.
            ProcessCommand delete = new("/bin/rm", ["-r", temporary.FullName], "/");
            await new ChildProcessRunner().RunAsync(delete, CancellationToken.None);
        }
    }
}
