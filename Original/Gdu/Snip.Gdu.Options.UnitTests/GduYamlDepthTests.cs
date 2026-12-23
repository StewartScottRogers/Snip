using System.Runtime.ExceptionServices;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>
/// Deep, long and hostile config files, each loaded on a thread with a 256 KB stack, where a reader that calls itself for
/// each level would end the process. Every message was measured from gdu 6.0.0 reading the same file as
/// <c>--config-file</c>, unless a test says otherwise. None has a time limit: work that grew faster than the file would
/// take minutes here.
/// </summary>
[TestClass]
public sealed class GduYamlDepthTests
{
    private const int SmallStack = 256 * 1024;
    private const string TooDeep = "exceeded max depth of 10000";

    private static string Repeat(string text, int count) => new StringBuilder(text.Length * count).Insert(0, text, count).ToString();

    private static string BlockMappings(int levels)
    {
        StringBuilder text = new();
        for (int level = 0; level < levels; level++)
        {
            text.Append(' ', level).Append("a:\n");
        }

        return text.ToString();
    }

    /// <summary>Loads <paramref name="yaml"/> as <c>c.yaml</c> on a small stack; returns the options and the lines gdu prints.</summary>
    private static (GduOptions Options, string Messages) LoadOnASmallStack(string yaml)
    {
        FakeConfigFileSystem files = new();
        files.Files["c.yaml"] = yaml;
        GduOptions options = new();
        IReadOnlyList<string> messages = [];
        ExceptionDispatchInfo? failure = null;
        Thread thread = new(
            () =>
            {
                try
                {
                    GduCommandLineResult result = GduCommandLine.Parse(["--config-file", "c.yaml"], files);
                    (options, messages) = (result.Options!, result.ConfigMessages);
                }
                catch (Exception exception)
                {
                    failure = ExceptionDispatchInfo.Capture(exception);
                }
            },
            SmallStack);
        thread.Start();
        thread.Join();
        failure?.Throw();
        return (options, string.Join('\n', messages));
    }

    private static void AssertRead(string yaml, string unknownSettings)
    {
        (GduOptions options, string messages) = LoadOnASmallStack("top: 3\n" + yaml);

        Assert.AreEqual("gdu: c.yaml: ignoring unknown settings: " + unknownSettings, messages);
        Assert.AreEqual(3L, options.Top);
    }

    private static void AssertIgnored(string yaml, string error)
    {
        Assert.AreEqual("gdu: ignoring the config file: c.yaml: yaml: " + error, LoadOnASmallStack(yaml).Messages);
    }

    [TestMethod]
    [DataRow("[", "]", 9000)]
    [DataRow("[", "]", 10000)]
    [DataRow("{", "}", 10000)]
    [DataRow("[k: ", "]", 10000)]
    [DataRow("{k: ", "}", 10000)]
    [DataRow("[{k: ", "}]", 5000)]
    public void Load_FlowCollectionsWithinTheLimit_AreRead(string opening, string closing, int count)
    {
        AssertRead("x: " + Repeat(opening, count) + "v" + Repeat(closing, count) + "\n", "x (line 2)");
    }

    [TestMethod]
    public void Load_ThreeThousandBlockMappings_AreRead()
    {
        AssertRead(BlockMappings(3000), "a (line 2)");
    }

    [TestMethod]
    [DataRow(9999, "x")]
    [DataRow(9998, "x: 1")]
    public void Load_BlockSequencesUpToTheLimit_AreRead(int sequences, string innermost)
    {
        AssertRead("a:\n  " + Repeat("- ", sequences) + innermost + "\n", "a (line 2)");
    }

    [TestMethod]
    public void Load_SequenceAlignedWithItsKey_IsNotCountedAsALevel()
    {
        AssertRead("a:\n" + Repeat("- ", 10000) + "x\nb:\n" + Repeat("- ", 10000) + "x\n", "a (line 2), b (line 4)");
    }

    /// <summary>The entries of the item's mapping are in one column only when every space after the dash counts.</summary>
    [TestMethod]
    public void Load_SeveralSpacesAfterADash_AreReadPast()
    {
        AssertRead("x:\n  -   a: 1\n      b: 2\n  -  -   c\n", "x (line 2)");
    }

    [TestMethod]
    public void Load_BlockAndFlowCollections_AreCountedApart()
    {
        AssertRead("a:\n  " + Repeat("- ", 9000) + Repeat("[", 9000) + Repeat("]", 9000) + "\n", "a (line 2)");
    }

    [TestMethod]
    [DataRow("sorting: ", "[", 50000, TooDeep)]
    [DataRow("sorting: ", "{", 50000, TooDeep)]
    [DataRow("x: ", "[", 10001, TooDeep)]
    [DataRow("x: ", "[k: ", 10001, TooDeep)]
    [DataRow("x: ", "{k: ", 10001, TooDeep)]
    [DataRow("y: 1\nz: 2\nx: ", "[", 10001, "line 3: " + TooDeep)]
    [DataRow("x: 1\ny:\n- z\n- ", "[", 10001, "line 4: " + TooDeep)]
    [DataRow("#\n", "[", 10001, "line 2: " + TooDeep)]
    [DataRow("x: ", "[", 10000, "line 1: did not find expected node content")]
    public void Load_FlowCollectionsBeyondTheLimit_GiveGdusErrorAndIgnoreTheFile(string start, string opening, int count, string error)
    {
        AssertIgnored(start + Repeat(opening, count), error);
    }

    /// <summary>The line is that of the last key or item text, unless that is the first line: then it is the line that goes too deep.</summary>
    [TestMethod]
    [DataRow("", 50000, TooDeep)]
    [DataRow("", 10001, TooDeep)]
    [DataRow("a:\n  ", 10000, "line 2: " + TooDeep)]
    [DataRow("z: 1\ny: 1\na:\n  ", 10000, "line 3: " + TooDeep)]
    [DataRow("z: 1\ny: 1\na:\n", 10001, "line 3: " + TooDeep)]
    [DataRow("- x\n- y\n- z\n-\n  ", 10000, "line 3: " + TooDeep)]
    [DataRow("- x\n-\n-\n  ", 10000, "line 4: " + TooDeep)]
    [DataRow("a: 1\nb:\n - [x]\n -\n  ", 10000, "line 3: " + TooDeep)]
    [DataRow("a: 1\nb:\n - c:\n     x\n -\n  ", 10000, "line 4: " + TooDeep)]
    public void Load_BlockSequencesBeyondTheLimit_GiveGdusErrorAndIgnoreTheFile(string start, int count, string error)
    {
        AssertIgnored(start + Repeat("- ", count) + "x\n", error);
    }

    [TestMethod]
    public void Load_MappingInTenThousandSequences_IsBeyondTheLimit()
    {
        AssertIgnored(Repeat("- ", 10000) + "x: 1\n", TooDeep);
    }

    /// <summary>
    /// The reader takes an alias for plain text (ADR-0123), so aliases that would stand for 9^39 nodes stay as they are.
    /// gdu prints the same line, as it expands nothing under a key it does not know.
    /// </summary>
    [TestMethod]
    public void Load_AliasesOfAliases_ExpandNothing()
    {
        StringBuilder text = new("a0: &a0 [x, x]\n");
        for (int level = 1; level < 40; level++)
        {
            text.Append($"a{level}: &a{level} [{Repeat($"*a{level - 1}, ", 9)}]\n");
        }

        AssertRead(text + "a40: &a40 [*a40]\n", string.Join(", ", Enumerable.Range(0, 41).Select(level => $"a{level} (line {level + 2})")));
    }

    [TestMethod]
    public void Load_ManyMegabytesOfOneThing_IsRead()
    {
        AssertRead("x:\n  " + Repeat("- ", 9000) + Repeat("w", 5_000_000) + "\n", "x (line 2)");
        AssertRead("x: a\n" + Repeat("  word\n", 400_000), "x (line 2)");
        AssertRead("x: [" + Repeat("[a: b],", 300_000) + "]\n", "x (line 2)");
        AssertRead("x:\n" + Repeat("  " + Repeat("- ", 5000) + "x\n", 50), "x (line 2)");
        AssertRead("x:\n" + Repeat("- a: x\n  b: y\n", 200_000), "x (line 2)");
    }

    /// <summary>gdu refuses a key of more than 1,024 characters, which the reader does not; the time and memory are what this checks.</summary>
    [TestMethod]
    public void Load_KeyOfFiveMegabytes_IsRead()
    {
        string key = new('k', 5_000_000);

        AssertRead(key + ": 1\n", key + " (line 2)");
    }
}
