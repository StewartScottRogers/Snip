using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Output;

/// <summary>Every file name and message is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SplitVerbTests
{
    private const string Records = "a=1,b=x\na=2,b=y\na=3,b=x\nb=z\n";

    [TestMethod]
    [DataRow("-n 3", "split_1.dkvp:[a=1,b=x|a=2,b=y|a=3,b=x] split_2.dkvp:[b=z]")]
    [DataRow("-n -2", "split_0.dkvp:[a=3,b=x|b=z] split_1.dkvp:[a=1,b=x|a=2,b=y]")]
    [DataRow("-m 3", "split_1.dkvp:[a=1,b=x|b=z] split_2.dkvp:[a=2,b=y] split_3.dkvp:[a=3,b=x]")]
    [DataRow("-g b", "split_x.dkvp:[a=1,b=x|a=3,b=x] split_y.dkvp:[a=2,b=y] split_z.dkvp:[b=z]")]
    [DataRow("-g a,b", "split_1_x.dkvp:[a=1,b=x] split_2_y.dkvp:[a=2,b=y] split_3_x.dkvp:[a=3,b=x] split_ungrouped.dkvp:[b=z]")]
    [DataRow("-g a,b -j + --prefix p", "p+1%2Bx.dkvp:[a=1,b=x] p+2%2By.dkvp:[a=2,b=y] p+3%2Bx.dkvp:[a=3,b=x] p_ungrouped.dkvp:[b=z]")]
    [DataRow("-n 9 -j - --prefix p --suffix csv", "p_1.csv:[a=1,b=x|a=2,b=y|a=3,b=x|b=z]")]
    public void Run_Mode_WritesMillersFilesAndPassesNothingOn(string flags, string expected)
    {
        OutputVerbRun run = new(SplitVerb.Entry);

        Assert.AreEqual(string.Empty, run.Run(Records, flags.Split(' ')));

        Assert.AreEqual(expected, FilesOf(run));
        Assert.AreEqual(0, run.Outputs.OpenCount);
        Assert.IsEmpty(run.Outputs.Folders);
    }

    [TestMethod]
    [DataRow("-n")]
    [DataRow("-m")]
    public void Run_AppendAndPassOn_KeepsTheFileAndTheRecords(string mode)
    {
        OutputVerbRun run = new(SplitVerb.Entry);
        run.Outputs.Files["split_1.dkvp"] = "old";

        Assert.AreEqual(Records, run.Run(Records, mode, "1", "-a", "-v"));

        StringAssert.StartsWith(run.Outputs.Files["split_1.dkvp"], "old[a=1,b=x");
    }

    [TestMethod]
    public void Run_EmptyPrefix_LeavesTheJoinerOutOfAGroupNameOnly()
    {
        OutputVerbRun run = new(SplitVerb.Entry);

        run.Run("a=1\n", "-g", "a", "--prefix", string.Empty);
        run.Run("a=1\n", "-n", "1", "--prefix", string.Empty);

        Assert.AreEqual("1.dkvp:[a=1] _1.dkvp:[a=1]", FilesOf(run));
    }

    [TestMethod]
    [DataRow("../../x/y z", "split_..%2F..%2Fx%2Fy+z.dkvp")]
    [DataRow("C:\\x", "split_C%3A%5Cx.dkvp")]
    [DataRow("a\0b", "split_a%00b.dkvp")]
    [DataRow("\u00e9~*-_.", "split_%C3%A9~%2A-_..dkvp")]
    [DataRow("", "split_.dkvp")]
    public void Run_GroupValue_IsEscapedInTheFileName(string value, string expected)
    {
        OutputVerbRun run = new(SplitVerb.Entry);

        run.Run($"a={value}\n", "-g", "a");

        Assert.AreEqual(expected, run.Outputs.Files.Keys.Single());
    }

    [TestMethod]
    public void OfGroup_JoinedValuesTooLong_ThrowsBeforeAnyTextIsMade()
    {
        SplitFileNames names = new(new SplitSettings(), "dkvp", _ => throw new AssertFailedException("A value's text was made."));
        MillerMap record = VerbTestRun.DeepRecords(100_000).Single();

        MillerTextTooLongException exception = Assert.ThrowsExactly<MillerTextTooLongException>(() => names.OfGroup(record, ["a", "x"]));

        Assert.AreEqual("mlr: a text joined from several values would be 20000000002 characters, which is too long.", exception.Message);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("aZ09-_.~ ")]
    [DataRow("/\\:\n\"[]{}+%")]
    [DataRow("\u00e9\u20ac\U0001F600")]
    public void EscapedLengthOf_Text_IsTheLengthOfTheEscapedText(string text) =>
        Assert.AreEqual(Uri.EscapeDataString(text).Replace("%20", "+", StringComparison.Ordinal).Length, SplitFileNames.EscapedLengthOf(text));

    /// <summary>Latin-1 data: mlr writes <c>split_%E9.dkvp</c> and <c>split_%E8.dkvp</c>, two files.</summary>
    [TestMethod]
    public void Run_GroupValuesOfBytesThatAreNotUtf8_EachNameAFileOfTheirOwn()
    {
        OutputVerbRun run = new(SplitVerb.Entry);
        char first = MillerTextEncoding.HoldByte(0xE9);
        char second = MillerTextEncoding.HoldByte(0xE8);

        run.Run($"a={first}\na={second}\n", "-g", "a");

        CollectionAssert.AreEquivalent(new[] { "split_%E9.dkvp", "split_%E8.dkvp" }, run.Outputs.Files.Keys.ToArray());
    }

    [TestMethod]
    public void Run_UnescapedGroupValue_NamesTheFileAsItIs()
    {
        OutputVerbRun run = new(SplitVerb.Entry);

        run.Run("a=x/y z\n", "-g", "a", "-e");

        Assert.AreEqual("split_x/y z.dkvp", run.Outputs.Files.Keys.Single());
    }

    [TestMethod]
    [DataRow("-n 1", "split_1.dkvp")]
    [DataRow("-g a", "split_1.dkvp")]
    [DataRow("-g c", "split_ungrouped.dkvp")]
    public void Run_Folder_IsMadeFirstAndHoldsTheFiles(string flags, string name)
    {
        OutputVerbRun run = new(SplitVerb.Entry);

        run.Run("a=1\n", [.. flags.Split(' '), "--folder", "f/g"]);

        CollectionAssert.AreEqual(new[] { "f/g" }, run.Outputs.Folders);
        Assert.AreEqual(Path.Combine("f", "g", name), run.Outputs.Files.Keys.Single());
    }

    /// <summary>mlr keeps 256 files open. The 257th closes the least recently used, which a later record opens again to append.</summary>
    [TestMethod]
    public void Run_MoreFilesThanStayOpen_ReopensTheClosedOneToAppend()
    {
        OutputVerbRun run = new(SplitVerb.Entry);
        IEnumerable<int> values = [.. Enumerable.Range(1, 256), 1, 257, 2, 1];

        run.Run(string.Concat(values.Select(value => $"a={value}\n")), "-g", "a");

        Assert.HasCount(257, run.Outputs.Files);
        Assert.AreEqual(256, run.Outputs.MostOpen);
        Assert.AreEqual("[a=1|a=1|a=1]", run.Outputs.Files["split_1.dkvp"]);
        Assert.AreEqual("[a=2][a=2]", run.Outputs.Files["split_2.dkvp"]);
        Assert.AreEqual("[a=3]", run.Outputs.Files["split_3.dkvp"]);
        Assert.AreEqual(0, run.Outputs.OpenCount);
    }

    [TestMethod]
    [DataRow("-n 1 --prefix bad", "mlr: open bad_1.dkvp: no such file or directory\n", 1, DisplayName = "-n cannot open")]
    [DataRow("-g a --prefix bad", "mlr: open bad_1.dkvp: no such file or directory\n", 1, DisplayName = "-g cannot open")]
    [DataRow("-n 1 --prefix format", "mlr: output file format \"nosuch\" not found\n", 1, DisplayName = "no such format")]
    [DataRow("-n 1 --prefix full", "mlr: full_1.dkvp is full\n", 1, DisplayName = "-n full before the next file")]
    [DataRow("-n 9 --prefix full", "mlr: full_1.dkvp is full\n", 1, DisplayName = "-n full at the end")]
    [DataRow("-m 1 --prefix full", "mlr: file-close error: full_1.dkvp is full\n", 1, DisplayName = "-m full")]
    [DataRow("-n 1 --folder bad", "mlr split: could not create output folder bad: mkdir bad: not a directory\n", 1, DisplayName = "folder")]
    [DataRow("-n 0", "panic: runtime error: integer divide by zero\n", 2, DisplayName = "-n 0")]
    [DataRow("-m 0", "panic: runtime error: integer divide by zero\n", 2, DisplayName = "-m 0")]
    public void Run_Failure_StopsWithMillersMessage(string flags, string expected, int exitCode)
    {
        OutputVerbStoppedException exception = new OutputVerbRun(SplitVerb.Entry).Fail(Records, flags.Split(' '));

        Assert.AreEqual((expected, exitCode), (exception.StandardErrorText, exception.ExitCode));
    }

    [TestMethod]
    public void Run_SeveralFilesFull_ReportsTheFirstLast()
    {
        OutputVerbRun run = new(SplitVerb.Entry);

        OutputVerbStoppedException exception = run.Fail(Records, "-m", "2", "--prefix", "full");

        Assert.AreEqual("mlr: file-close error: full_2.dkvp is full\n", run.StandardError);
        Assert.AreEqual("mlr: file-close error: full_1.dkvp is full\n", exception.StandardErrorText);
    }

    [TestMethod]
    [DataRow("-n", "0")]
    [DataRow("-g", "a")]
    public void Run_NoRecords_WritesNothing(string mode, string value)
    {
        OutputVerbRun run = new(SplitVerb.Entry);

        run.Run(string.Empty, mode, value);

        Assert.IsEmpty(run.Outputs.Files);
    }

    [TestMethod]
    [DataRow("", "mlr split: -n, -g, or -s is required\n")]
    [DataRow("-n 1 -m 1", "mlr split: -n, -g, and -s are mutually exclusive\n")]
    [DataRow("-m 1 -g a", "mlr split: -n, -g, and -s are mutually exclusive\n")]
    [DataRow("-n 1 -g a", "mlr split: -n, -g, and -s are mutually exclusive\n")]
    [DataRow("-n 1 -q", "mlr split: output format not recognized\n")]
    [DataRow("-n x", "mlr split: could not scan flag \"x\" argument \"x\" as int\n")]
    [DataRow("-n", "panic: runtime error: index out of range [3] with length 3\n")]
    [DataRow("-g", "mlr split: option \"-g\" missing argument(s)\n")]
    [DataRow("--prefix", "mlr split: option \"--prefix\" missing argument(s)\n")]
    [DataRow("--suffix", "mlr split: option \"--suffix\" missing argument(s)\n")]
    [DataRow("--folder", "mlr split: option \"--folder\" missing argument(s)\n")]
    [DataRow("-j", "mlr split: option \"-j\" missing argument(s)\n")]
    public void Parse_BadArguments_AreRefused(string arguments, string expected) =>
        Assert.AreEqual(expected, new OutputVerbRun(SplitVerb.Entry).Parse(arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Stop!.StandardError);

    private static string FilesOf(OutputVerbRun run) =>
        string.Join(' ', run.Outputs.Files.OrderBy(file => file.Key, StringComparer.Ordinal).Select(file => $"{file.Key}:{file.Value}"));
}
