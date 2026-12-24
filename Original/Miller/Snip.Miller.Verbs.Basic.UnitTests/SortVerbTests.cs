namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class SortVerbTests
{
    [TestMethod]
    [DataRow(new[] { "-f", "k" }, new[] { 6, 12, 9, 11, 7, 8, 2, 1, 3, 10, 5, 4 })]
    [DataRow(new[] { "-r", "k" }, new[] { 5, 3, 10, 1, 2, 8, 7, 11, 9, 12, 6, 4 })]
    [DataRow(new[] { "-c", "k" }, new[] { 6, 12, 9, 11, 7, 8, 1, 3, 10, 2, 5, 4 })]
    [DataRow(new[] { "-c", "-r", "k" }, new[] { 2, 5, 3, 10, 1, 8, 7, 11, 9, 12, 6, 4 })]
    [DataRow(new[] { "-n", "k" }, new[] { 12, 11, 8, 7, 9, 6, 2, 1, 3, 10, 5, 4 })]
    [DataRow(new[] { "-nf", "k" }, new[] { 12, 11, 8, 7, 9, 6, 2, 1, 3, 10, 5, 4 })]
    [DataRow(new[] { "-n", "-f", "k" }, new[] { 12, 11, 8, 7, 9, 6, 2, 1, 3, 10, 5, 4 })]
    [DataRow(new[] { "-n", "-r", "k" }, new[] { 5, 3, 10, 1, 2, 6, 9, 7, 8, 11, 12, 4 })]
    [DataRow(new[] { "-nr", "k" }, new[] { 5, 3, 10, 1, 2, 6, 9, 7, 8, 11, 12, 4 })]
    [DataRow(new[] { "-t", "k" }, new[] { 6, 12, 9, 11, 8, 7, 2, 3, 10, 1, 5, 4 })]
    [DataRow(new[] { "-t", "-r", "k" }, new[] { 5, 1, 3, 10, 2, 7, 8, 11, 9, 12, 6, 4 })]
    [DataRow(new[] { "-r", "-t", "k" }, new[] { 5, 1, 3, 10, 2, 7, 8, 11, 9, 12, 6, 4 })]
    public void Parse_Order_GivesMillersRecords(string[] flags, int[] expectedValues)
    {
        string output = VerbRun.Output(SortVerb.Verb, Fixtures.Sort, flags);

        Assert.AreEqual(Fixtures.Lines([.. expectedValues.Select(SortLine)]), output);
    }

    [TestMethod]
    public void Parse_MoveToHead_PutsSortFieldsFirst()
    {
        string output = VerbRun.Output(SortVerb.Verb, Fixtures.Sort, "-b", "-f", "v", "-nr", "k");

        Assert.AreEqual(
            Fixtures.Lines("v=1,k=a10", "v=10,k=a2", "v=11,k=1.5", "v=12,k=-3", "v=2,k=B", "v=3,k=a2", "v=5,k=b", "v=6,k=", "v=7,k=10", "v=8,k=9", "v=9,k=0x10", "v=4"),
            output);
    }

    [TestMethod]
    public void Parse_ManyGroups_SortsEveryGroup()
    {
        string input = string.Concat(Enumerable.Range(1, 20).Select(n => $"k={(n * 7) % 20}\n"));

        string output = VerbRun.Output(SortVerb.Verb, input, "-nr", "k");

        Assert.AreEqual(string.Concat(Enumerable.Range(0, 20).Reverse().Select(n => $"k={n}\n")), output);
    }

    [TestMethod]
    public void Parse_SecondKey_BreaksTies()
    {
        string output = VerbRun.Output(SortVerb.Verb, "a=1,b=2\na=1,b=1\na=0,b=3\n", "-f", "a", "-nr", "b");

        Assert.AreEqual("a=0,b=3\na=1,b=2\na=1,b=1\n", output);
    }

    [TestMethod]
    [DataRow(new string[0], "mlr sort: -f sort fields required\n")]
    [DataRow(new[] { "-q" }, "mlr sort: option \"-q\" not recognized\n")]
    [DataRow(new[] { "-f" }, "mlr sort: option \"-f\" missing argument(s)\n")]
    [DataRow(new[] { "-t" }, "mlr sort: option \"-t\" missing argument(s)\n")]
    [DataRow(new[] { "-n" }, "mlr sort: option \"-n\" missing argument(s)\n")]
    [DataRow(new[] { "-r" }, "mlr sort: option \"-r\" missing argument(s)\n")]
    [DataRow(new[] { "-n", "-r" }, "mlr sort: option \"-nr\" missing argument(s)\n")]
    [DataRow(new[] { "-n", "-f" }, "mlr sort: option \"-nf\" missing argument(s)\n")]
    [DataRow(new[] { "-c", "-r" }, "mlr sort: option \"-nr\" missing argument(s)\n")]
    [DataRow(new[] { "-t", "-r" }, "mlr sort: option \"-tr\" missing argument(s)\n")]
    [DataRow(new[] { "-r", "-t" }, "mlr sort: option \"-tr\" missing argument(s)\n")]
    [DataRow(new[] { "-c" }, "panic: runtime error: index out of range [3] with length 3\n")]
    public void Parse_BadFlag_GivesMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(SortVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.Sort, SortVerb.Usage);
    }

    /// <summary>Gives the line of <see cref="Fixtures.Sort"/> whose <c>v</c> is <paramref name="value"/>.</summary>
    private static string SortLine(int value) => Fixtures.Sort.Split('\n').Single(line => line.EndsWith($"v={value}", StringComparison.Ordinal));

    // Measured: mlr 6.24.0 with then put -q 'print NR'.
    [TestMethod]
    [DataRow(new[] { "-nr", "x" }, "1,3,4,2,5")]
    [DataRow(new[] { "-f", "k" }, "1,3,2,4,5")]
    public void Parse_GivesTheNextVerbEachRecordsOwnContext(string[] flags, string expected)
    {
        string numbers = VerbRun.RecordNumbers(SortVerb.Verb, Fixtures.Numbered, flags);

        Assert.AreEqual(expected, numbers);
    }
}
