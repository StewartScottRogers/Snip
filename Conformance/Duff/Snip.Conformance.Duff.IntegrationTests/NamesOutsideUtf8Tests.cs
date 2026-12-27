using System.Text;

namespace Snip.Conformance.Duff;

/// <summary>
/// Runs <c>snip duplicates</c> on Linux over names that are not UTF-8, held in <c>/bin/sh</c> variables because no .NET argument can hold
/// them: <c>bad</c> and the byte FF, and <c>c1</c>, the byte 9B and <c>31m</c>. It compares and lists them by their bytes as duff 0.5.2
/// does (ADR-0467), and never takes one for the file named <c>bad</c> and U+FFFD beside it. Exit code, standard output and standard error
/// are compared byte for byte.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class NamesOutsideUtf8Tests
{
    private const string MayBeAnother = "is a name that may stand for another file's, because it holds U+FFFD; skipping\n";

    // $1 is the folder to work in.
    private const string Prologue =
        "cd \"$1\" && bad=$(printf 'bad\\377') && like=$(printf 'bad\\357\\277\\275') && ctl=$(printf 'c1\\23331m') && mkdir d && ";

    private const string FilesOfOneText = "printf same > \"d/$bad\"; printf same > \"d/$ctl\"; printf same > ok; ";
    private const string Lookalikes = "printf 1111 > \"d/$bad\"; printf 2222 > \"d/$like\"; ";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("tool -f '' -r ok d")]
    [DataRow("tool -r ok d")]
    [DataRow("tool -re ok d")]
    [DataRow("tool -r0 ok d")]
    [DataRow("tool -rt -f '' ok d")]
    [DataRow("tool -rp -f '' d ok")]
    [DataRow("tool -f '' \"d/$bad\" \"d/$ctl\" ok")]
    [DataRow("tool -e \"d/$bad\" \"d/$ctl\" ok")]
    [DataRow("tool -0 \"d/$bad\" \"d/$ctl\" ok")]
    [DataRow("tool -e0 -- ok \"d/$ctl\" \"d/$bad\"")]
    [DataRow("printf '%s\\n' \"d/$bad\" \"d/$ctl\" ok | tool")]
    [DataRow("printf '%s\\n' \"d/$bad\" \"d/$ctl\" ok | tool -e")]
    [DataRow("printf '%s\\0' \"d/$bad\" \"d/$ctl\" ok | tool -0")]
    [DataRow("tool -f '' \"d/$bad\" \"d/no$bad\" \"no$ctl\" \"d/$ctl\"")]
    [DataRow("printf '%s\\n' \"no$bad\" \"no$ctl\" | tool")]
    [DataRow("tool -f \"$bad $ctl %n\" \"d/$bad\" ok")]
    [DataRow("tool -d \"$bad\" ok")]
    [DataRow("tool \"d/$bad\" \"d\"")]
    public async Task ANameThatIsNotUtf8_MatchesDuff(string command) => await AssertMatchesDuffAsync(FilesOfOneText + command);

    [TestMethod]
    [DataRow("-r")]
    [DataRow("-re")]
    [DataRow("-rt")]
    [DataRow("-r0")]
    public async Task Walk_LookalikesOfDifferentText_AreNoDuplicates_MatchesDuff(string options)
    {
        string script = $"{Lookalikes}tool {options} d";

        await AssertRunsAsync(script, string.Empty, string.Empty);
        await AssertMatchesDuffAsync(script);
    }

    [TestMethod]
    public async Task WorkingFolderNotUtf8_ItsOwnFilesAreRead_MatchesDuff()
    {
        const string Files =
            "mkdir \"d/$bad\" \"d/$like\"; printf 1111 > \"d/$bad/f\"; printf 1111 > \"d/$bad/g\"; printf 2222 > \"d/$like/f\"; printf 3333 > \"d/$like/g\"; ";

        await AssertMatchesDuffAsync(Files + "cd \"d/$bad\"; tool -t f g; tool f g");
    }

    // Byte 9B and the rest come out as they went in: the output is a pipe.
    [TestMethod]
    public async Task GivenNames_AreWrittenByTheirBytes() =>
        await AssertRunsAsync(FilesOfOneText + "tool -f '' \"d/$bad\" \"d/$ctl\"", "d/bad\u00ff\nd/c1\u009b31m\n", string.Empty);

    // duff reads a real U+FFFD it is given. snip cannot tell it from a byte that another program lost, and leaves it out (ADR-0447).
    [TestMethod]
    public async Task GivenNames_WithAReplacementCharacter_AreLeftOut()
    {
        string warning = Latin1Of($"duff: d/bad\uFFFD {MayBeAnother}");
        const string Files = "printf same > \"d/$like\"; printf same > ok; ";

        await AssertRunsAsync(Files + "tool -e \"d/$like\" ok", string.Empty, warning);
        await AssertRunsAsync(Files + "printf '%s\\n' \"d/$like\" ok | tool -e", string.Empty, warning);
        await AssertRunsAsync(Files + "printf '%s\\0' \"d/$like\" ok | tool -e0", string.Empty, warning);
    }

    // The link is printed under its own name, and read as what it leads to.
    [TestMethod]
    public async Task LinkToALookalike_IsReadAsItsOwnTarget() =>
        await AssertRunsAsync(Lookalikes + "ln -s \"d/$bad\" link; printf 1111 > one; printf 2222 > two; tool -f '' -H link two one", "link\none\n", string.Empty);

    private static string Latin1Of(string text) => Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(text));

    private async Task AssertRunsAsync(string script, string expectedOutput, string expectedError)
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-duff-");
        try
        {
            (int exitCode, string output, string error) = await RunAsync(SnipTool, script, temporary.FullName);

            Assert.AreEqual(expectedOutput, output, script);
            Assert.AreEqual(expectedError, error, script);
            Assert.AreEqual(0, exitCode, script);
        }
        finally
        {
            await DeleteAsync(temporary);
        }
    }

    // Both run in folders made by the same script, one after the other under the same name, so that a walk meets the names in the same order.
    private async Task AssertMatchesDuffAsync(string script)
    {
        string? duff = UpstreamEnvironment.Find("duff", System.Environment.GetEnvironmentVariable);
        if (duff is null)
        {
            Assert.Inconclusive($"duff is not installed: set {UpstreamEnvironment.VariableName("duff")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-duff-");
        try
        {
            string folder = Path.Combine(temporary.FullName, "fixture");
            Directory.CreateDirectory(folder);
            (int ExitCode, string Output, string Error) expected = await RunAsync($"tool() {{ '{duff}' \"$@\"; }}; ", script, folder);
            await DeleteAsync(new DirectoryInfo(folder));
            Directory.CreateDirectory(folder);
            (int ExitCode, string Output, string Error) actual = await RunAsync(SnipTool, script, folder);

            Assert.AreEqual(expected, actual, script);
        }
        finally
        {
            await DeleteAsync(temporary);
        }
    }

    private static string SnipTool => $"tool() {{ '{Path.Combine(AppContext.BaseDirectory, "snip")}' duplicates \"$@\"; }}; ";

    // The streams are read as Latin-1, which keeps every byte.
    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string tool, string script, string folder)
    {
        ProcessCommand command = new("/bin/sh", ["-c", tool + Prologue + script, "sh", folder], folder);
        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        return (result.ExitCode, Encoding.Latin1.GetString(result.StandardOutput.Span), Encoding.Latin1.GetString(result.StandardError.Span));
    }

    // rm, because .NET cannot delete a file whose name it cannot read. It is given the one folder this test made.
    private static async Task DeleteAsync(DirectoryInfo folder) =>
        await new ChildProcessRunner().RunAsync(new ProcessCommand("/bin/rm", ["-r", folder.FullName], "/"), CancellationToken.None);
}
